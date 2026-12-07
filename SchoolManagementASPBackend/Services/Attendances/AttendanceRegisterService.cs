using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Attendances;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.Repositories.Attendances;

namespace SchoolManagementASPBackend.Services.Attendances;

public sealed class AttendanceRegisterService(IAttendanceRegisterRepository repository)
{
    private sealed record Change(int Index, int StudentId, string Status, byte[]? ExpectedVersion);
    private static readonly JsonSerializerOptions ReceiptJson = new(JsonSerializerDefaults.Web);

    public Task<AttendanceRegisterResponse> GetRegisterAsync(
        int sessionId, int userId, bool isAdmin, PageQuery page, string? searchTerm, string? markStatus, CancellationToken ct)
    {
        ValidateSessionId(sessionId);
        searchTerm = searchTerm?.Trim().ToUpperInvariant();
        if (searchTerm?.Length > 100)
            throw new ArgumentException("SearchTerm must be at most 100 characters.");
        if (searchTerm?.Length == 0)
            searchTerm = null;

        if (markStatus is not null)
            markStatus = string.Equals(markStatus.Trim(), "Unmarked", StringComparison.OrdinalIgnoreCase)
                ? "Unmarked" : AttendanceService.ValidateStatus(markStatus);

        return repository.InSessionTransactionAsync(sessionId, async () =>
        {
            var session = await RequireAccessAsync(sessionId, userId, isAdmin, ct);
            var roster = await repository.PrepareRosterAsync(session.Header, ct);
            var data = await repository.ReadRegisterAsync(session.Header, roster, page, searchTerm, markStatus, ct);
            var response = new AttendanceRegisterResponse
            {
                Session = session.Header,
                RosterState = roster.State.ToString().ToLowerInvariant(),
                EligibilityInstantUtc = roster.State == AttendanceRosterState.Unknown ? null : roster.EligibilityInstantUtc,
                Totals = data.Totals,
                Students = data.Students
            };
            response.SetPage(page, data.TotalCount);
            return response;
        }, ct);
    }

    public Task<SaveAttendanceMarksResponse> SaveAsync(
        int sessionId, int userId, bool isAdmin, string? key, SaveAttendanceMarksRequest request, CancellationToken ct)
    {
        ValidateSessionId(sessionId);

        return repository.InSessionTransactionAsync(sessionId, async () =>
        {
            var session = await RequireAccessAsync(sessionId, userId, isAdmin, ct);
            if (key is null || key.Length is < 1 or > 128 || key.Any(character => character is < '!' or > '~'))
                throw new ArgumentException("Idempotency-Key must contain 1 to 128 visible ASCII characters.");

            var payloadHash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
                request.Marks?.Select(item => item is null ? null : new
                {
                    item.StudentId, item.Status, item.ExpectedVersion, item.HasExpectedVersion
                }),
                ReceiptJson)));

            var receipt = await repository.GetReceiptAsync(sessionId, userId, key, ct);
            if (receipt is not null)
            {
                if (receipt.PayloadHash != payloadHash)
                    throw new DuplicateResourceException("Idempotency-Key was already used with a different payload.");
                return JsonSerializer.Deserialize<SaveAttendanceMarksResponse>(receipt.ResponseJson, ReceiptJson)!;
            }

            var changes = ValidateChanges(request);
            var roster = await repository.PrepareRosterAsync(session.Header, ct);
            var ids = changes.Select(change => change.StudentId).ToArray();
            var existing = await repository.GetMarksAsync(sessionId, ids, ct);
            var newIds = changes.Where(change => change.ExpectedVersion is null)
                .Select(change => change.StudentId).ToArray();
            var expected = roster.State == AttendanceRosterState.Verified && newIds.Length > 0
                ? await repository.GetExpectedStudentIdsAsync(sessionId, newIds, ct)
                : [];

            var invalid = new List<AttendanceRowError>();
            var conflicts = new List<AttendanceRowError>();
            foreach (var change in changes)
            {
                existing.TryGetValue(change.StudentId, out var mark);
                if (change.ExpectedVersion is { } version)
                {
                    if (mark is null || !mark.RowVersion.AsSpan().SequenceEqual(version))
                        conflicts.Add(new(change.Index, change.StudentId, "StaleVersion"));
                }
                else if (mark is not null)
                    conflicts.Add(new(change.Index, change.StudentId, "MarkAlreadyExists"));
                else if (roster.State != AttendanceRosterState.Verified)
                    invalid.Add(new(change.Index, change.StudentId,
                        roster.State == AttendanceRosterState.Provisional ? "SessionNotStarted" : "RosterUnknown"));
                else if (!expected.Contains(change.StudentId))
                    invalid.Add(new(change.Index, change.StudentId, "StudentNotExpected"));
            }

            if (invalid.Count > 0)
                throw new AttendanceBatchException(400, "One or more marks cannot be saved.", [.. invalid, .. conflicts]);
            if (conflicts.Count > 0)
                throw new AttendanceBatchException(409, "One or more marks changed. Refresh the register.", conflicts);

            var saved = new List<Attendance>(changes.Count);
            foreach (var change in changes)
            {
                if (existing.TryGetValue(change.StudentId, out var mark))
                    repository.ChangeMark(mark, change.Status);
                else
                {
                    mark = new Attendance
                    {
                        StudentId = change.StudentId,
                        ClassSessionId = sessionId,
                        Status = change.Status
                    };
                    repository.AddMark(mark);
                }
                saved.Add(mark);
            }

            try
            {
                await repository.SaveChangesAsync(ct);
            }
            catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException ||
                exception.InnerException is SqlException { Number: 2601 or 2627 })
            {
                var affectedIds = exception.Entries.Select(entry => entry.Entity).OfType<Attendance>()
                    .Select(mark => mark.StudentId).ToHashSet();
                var code = exception is DbUpdateConcurrencyException ? "StaleVersion" : "MarkAlreadyExists";
                throw new AttendanceBatchException(409, "One or more marks changed. Refresh the register.",
                    changes.Where(change => affectedIds.Count == 0 || affectedIds.Contains(change.StudentId))
                        .Select(change => new AttendanceRowError(change.Index, change.StudentId, code)).ToArray());
            }

            var response = new SaveAttendanceMarksResponse(sessionId,
                saved.Select(mark => new SavedAttendanceMark(mark.StudentId, mark.Id, mark.Status, mark.RowVersion)).ToArray());
            repository.AddReceipt(new AttendanceSaveReceipt
            {
                ClassSessionId = sessionId,
                UserId = userId,
                Key = key,
                PayloadHash = payloadHash,
                ResponseJson = JsonSerializer.Serialize(response, ReceiptJson)
            });
            await repository.SaveChangesAsync(ct);
            return response;
        }, ct);
    }

    private async Task<AttendanceRegisterSession> RequireAccessAsync(
        int sessionId, int userId, bool isAdmin, CancellationToken ct)
    {
        var session = await repository.GetSessionAsync(sessionId, ct)
            ?? throw new ResourceNotFoundException("Class session not found.");
        if (!isAdmin && session.TeacherUserId != userId)
            throw new ForbiddenAccessException("You are not assigned to this class.");
        return session;
    }

    private static void ValidateSessionId(int sessionId)
    {
        if (sessionId <= 0)
            throw new InvalidResourceIdException("Invalid class session ID.");
    }

    private static List<Change> ValidateChanges(SaveAttendanceMarksRequest request)
    {
        if (request.Marks is not { Count: >= 1 and <= 500 } marks)
            throw new ArgumentException("Send between 1 and 500 changed marks.");

        var errors = new List<AttendanceRowError>();
        var changes = new List<Change>(marks.Count);
        var seen = new HashSet<int>();
        for (var index = 0; index < marks.Count; index++)
        {
            var item = marks[index];
            if (item is null || item.StudentId <= 0)
            {
                errors.Add(new(index, item?.StudentId, "InvalidStudentId"));
                continue;
            }
            if (!seen.Add(item.StudentId))
            {
                errors.Add(new(index, item.StudentId, "DuplicateStudentId"));
                continue;
            }
            if (!item.HasExpectedVersion)
            {
                errors.Add(new(index, item.StudentId, "ExpectedVersionRequired"));
                continue;
            }

            var version = new byte[8];
            if (item.ExpectedVersion is { } token &&
                (!Convert.TryFromBase64String(token, version, out var length) || length != version.Length))
            {
                errors.Add(new(index, item.StudentId, "InvalidExpectedVersion"));
                continue;
            }

            try
            {
                changes.Add(new(index, item.StudentId, AttendanceService.ValidateStatus(item.Status),
                    item.ExpectedVersion is null ? null : version));
            }
            catch (ArgumentException)
            {
                errors.Add(new(index, item.StudentId, "InvalidStatus"));
            }
        }
        if (errors.Count > 0)
            throw new AttendanceBatchException(400, "The request contains invalid marks.", errors);
        return changes;
    }
}
