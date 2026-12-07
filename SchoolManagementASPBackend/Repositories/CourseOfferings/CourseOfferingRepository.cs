using SchoolManagementASPBackend.DTOs.CourseOfferings;
using SchoolManagementASPBackend.DTOs.Enrollments;
﻿using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.Repositories.Enrollments;

namespace SchoolManagementASPBackend.Repositories.CourseOfferings
{
    public class CourseOfferingRepository : ICourseOfferingRepository
    {
        private readonly SchoolDbContext _context;
        public CourseOfferingRepository(SchoolDbContext context)
        {
            _context = context;
        }
        private static readonly PageSorting<CourseOfferingResponse> Sorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["courseId"] = x => x.CourseId,
                ["courseName"] = x => x.CourseName,
                ["teacherId"] = x => x.TeacherId,
                ["teacherName"] = x => x.TeacherName,
                ["semesterId"] = x => x.SemesterId,
                ["semesterName"] = x => x.SemesterName,
                ["semesterStartDate"] = x => x.SemesterStartDate,
                ["activeEnrollmentCount"] = x => x.ActiveEnrollmentCount,
            },
            x => x.Id);

        private IQueryable<Enrollment> ActiveEnrollments() =>
            _context.Enrollments.Where(enrollment => enrollment.Status == EnrollmentStatuses.Enrolled);

        private IQueryable<CourseOfferingResponse> ProjectOfferings(IQueryable<CourseOffering> offerings)
        {
            var activeEnrollments = ActiveEnrollments();
            return offerings.Select(offering => new CourseOfferingResponse
            {
                Id = offering.Id,
                CourseId = offering.CourseId,
                CourseCode = offering.Course.Code,
                CourseName = offering.Course.Name,
                DepartmentId = offering.Course.DepartmentId,
                DepartmentName = offering.Course.Department.Name,
                TeacherId = offering.TeacherId,
                TeacherName = offering.Teacher.User.FirstName + " " + offering.Teacher.User.LastName,
                SemesterId = offering.SemesterId,
                SemesterName = offering.Semester.Name,
                SemesterStartDate = offering.Semester.StartDate,
                AcademicSessionId = offering.Semester.AcademicSessionId,
                AcademicSessionName = offering.Semester.AcademicSession.Name,
                ActiveEnrollmentCount = activeEnrollments.Count(enrollment => enrollment.CourseOfferingId == offering.Id)
            });
        }

        private IQueryable<CourseOffering> ApplyScope(CourseOfferingOverviewScope scope)
        {
            var query = _context.CourseOfferings.AsNoTracking();
            if (scope.AcademicSessionId is int academicSessionId)
                query = query.Where(offering => offering.Semester.AcademicSessionId == academicSessionId);
            if (scope.SemesterId is int semesterId)
                query = query.Where(offering => offering.SemesterId == semesterId);
            if (scope.DepartmentId is int departmentId)
                query = query.Where(offering => offering.Course.DepartmentId == departmentId);
            return query;
        }

        public Task<(List<CourseOfferingResponse> Items, int TotalCount)> GetAllCourseOfferingsAsync(
            PageQuery pageQuery, CancellationToken cancellationToken,
            int? courseId = null, int? academicSessionId = null, int? semesterId = null,
            int? departmentId = null, int? teacherId = null, string? searchTerm = null, int? programmeId = null)
        {
            var query = ApplyScope(new CourseOfferingOverviewScope(academicSessionId, semesterId, departmentId));
            if (courseId.HasValue)
                query = query.Where(offering => offering.CourseId == courseId.Value);
            if (teacherId.HasValue)
                query = query.Where(offering => offering.TeacherId == teacherId.Value);
            if (programmeId.HasValue)
                query = query.Where(offering => _context.CurriculumCourses.Any(placement =>
                    placement.CourseId == offering.CourseId && placement.Curriculum.ProgrammeId == programmeId.Value));
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLowerInvariant();
                query = query.Where(offering =>
                    offering.Course.Code.ToLower().Contains(term) ||
                    offering.Course.Name.ToLower().Contains(term) ||
                    (offering.Teacher.User.FirstName + " " + offering.Teacher.User.LastName).ToLower().Contains(term) ||
                    offering.Course.Department.Name.ToLower().Contains(term));
            }

            return Sorting.ReadAsync(ProjectOfferings(query), pageQuery, "courseName", cancellationToken);
        }

        public async Task<CourseOfferingOverviewResponse> GetOverviewAsync(
            CourseOfferingOverviewScope scope, CancellationToken cancellationToken)
        {
            var offerings = ApplyScope(scope);
            var departments = await offerings
                .GroupBy(offering => new { offering.Course.DepartmentId, DepartmentName = offering.Course.Department.Name })
                .Select(group => new { group.Key.DepartmentId, group.Key.DepartmentName, OfferingCount = group.Count() })
                .OrderBy(row => row.DepartmentName).ThenBy(row => row.DepartmentId)
                .ToListAsync(cancellationToken);

            if (departments.Count == 0)
                return new CourseOfferingOverviewResponse(scope, new CourseOfferingOverviewTotals(0, 0, 0, 0), []);

            var activeCounts = await (
                from offering in offerings
                join enrollment in ActiveEnrollments() on offering.Id equals enrollment.CourseOfferingId
                group enrollment by offering.Course.DepartmentId into department
                select new { DepartmentId = department.Key, Count = department.Count() })
                .ToDictionaryAsync(row => row.DepartmentId, row => row.Count, cancellationToken);
            var distinctCourseCount = await offerings.Select(offering => offering.CourseId).Distinct().CountAsync(cancellationToken);
            var distinctTeacherCount = await offerings.Select(offering => offering.TeacherId).Distinct().CountAsync(cancellationToken);

            var breakdown = departments.Select(row => new CourseOfferingDepartmentBreakdown(
                row.DepartmentId, row.DepartmentName, row.OfferingCount, activeCounts.GetValueOrDefault(row.DepartmentId)))
                .ToArray();
            var totals = new CourseOfferingOverviewTotals(
                breakdown.Sum(row => row.OfferingCount), distinctCourseCount, distinctTeacherCount,
                breakdown.Sum(row => row.ActiveEnrollmentCount));
            return new CourseOfferingOverviewResponse(scope, totals, breakdown);
        }

        public async Task<CourseOfferingResponse?> GetCourseOfferingByIdAsync(
            int id, CancellationToken cancellationToken, bool includeEnrollmentCounts = false)
        {
            var offerings = _context.CourseOfferings.AsNoTracking().Where(offering => offering.Id == id);
            var headers = ProjectOfferings(offerings);
            if (!includeEnrollmentCounts)
                return await headers.FirstOrDefaultAsync(cancellationToken);

            var detail = await (
                from header in headers
                join offeringCounts in offerings.SelectEnrollmentCounts() on header.Id equals offeringCounts.CourseOfferingId
                select new { Header = header, Counts = offeringCounts })
                .FirstOrDefaultAsync(cancellationToken);
            if (detail is null)
                return null;

            var counts = detail.Counts;
            detail.Header.EnrollmentCounts = new EnrollmentCounts(
                counts.TotalCount, counts.EnrolledCount, counts.DroppedCount, counts.CompletedCount);
            detail.Header.ActiveEnrollmentCount = counts.EnrolledCount;
            return detail.Header;
        }

        public Task<Dictionary<int, CourseOfferingResponse>> ReadSemesterOfferingsAsync(
            int semesterId, int[] courseIds, CancellationToken cancellationToken) =>
            courseIds.Length == 0
                ? Task.FromResult(new Dictionary<int, CourseOfferingResponse>())
                : ProjectOfferings(_context.CourseOfferings.AsNoTracking()
                        .Where(offering => offering.SemesterId == semesterId && courseIds.Contains(offering.CourseId)))
                    .ToDictionaryAsync(offering => offering.CourseId, cancellationToken);

        public async Task<IReadOnlyList<CourseOfferingResponse>> CreateBulkAsync(
            int semesterId, IReadOnlyList<CourseOffering> offerings, CancellationToken cancellationToken)
        {
            _context.CourseOfferings.AddRange(offerings);
            try
            {
                // One relational SaveChanges commits the entire batch or rolls it back.
                await SaveOfferingAsync(cancellationToken);
            }
            catch (DuplicateResourceException)
            {
                var courseIds = offerings.Select(offering => offering.CourseId).ToArray();
                var conflicts = await _context.CourseOfferings.AsNoTracking()
                    .Where(offering => offering.SemesterId == semesterId && courseIds.Contains(offering.CourseId))
                    .Select(offering => offering.CourseId).OrderBy(id => id).ToArrayAsync(cancellationToken);
                throw new BulkCourseOfferingException(409, "These courses are already offered in the selected semester.",
                    conflicts.Length > 0 ? conflicts : courseIds);
            }

            var ids = offerings.Select(offering => offering.Id).ToArray();
            var rows = await ProjectOfferings(_context.CourseOfferings.AsNoTracking().Where(offering => ids.Contains(offering.Id)))
                .ToDictionaryAsync(offering => offering.Id, cancellationToken);
            return ids.Select(id => rows[id]).ToArray();
        }

        public async Task<CourseOfferingResponse> CreateCourseOfferingAsync(CourseOffering courseOffering, CancellationToken cancellationToken)
        {
            _context.CourseOfferings.Add(courseOffering);
            await SaveOfferingAsync(cancellationToken);

            return await ProjectOfferings(_context.CourseOfferings.AsNoTracking().Where(offering => offering.Id == courseOffering.Id))
                .FirstAsync(cancellationToken);
        }

        public async Task UpdateCourseOfferingAsync(int id, CourseOffering courseOffering, CancellationToken cancellationToken)
        {

            var existing = await _context.CourseOfferings
                .FirstOrDefaultAsync(co => co.Id == id, cancellationToken);
            if (existing == null)
            {
                throw new ResourceNotFoundException("Course offering not found");
            }
            existing.CourseId = courseOffering.CourseId;
            existing.TeacherId = courseOffering.TeacherId;
            existing.SemesterId = courseOffering.SemesterId;
       

            await SaveOfferingAsync(cancellationToken);
        
        }

        public async Task DeleteCourseOfferingAsync(int id, CancellationToken cancellationToken)
        {
            var existing = await _context.CourseOfferings
                .FirstOrDefaultAsync(co => co.Id == id, cancellationToken);
            if (existing == null)
            {
                throw new ResourceNotFoundException("Course offering not found");
            }
            const string blocked = "This course offering cannot be deleted because it has enrollments or class sessions.";
            if (await _context.Enrollments.AnyAsync(enrollment => enrollment.CourseOfferingId == id, cancellationToken) ||
                await _context.ClassSessions.AnyAsync(session => session.CourseOfferingId == id, cancellationToken))
                throw new ResourceHasActiveRecords(blocked);

            _context.CourseOfferings.Remove(existing);
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (
                SqlServerConstraint.IsForeignKeyViolation(exception, "FK_Enrollments_CourseOfferings_CourseOfferingId") ||
                SqlServerConstraint.IsForeignKeyViolation(exception, "FK_ClassSessions_CourseOfferings_CourseOfferingId"))
            {
                throw new ResourceHasActiveRecords(blocked);
            }
        }

        private async Task SaveOfferingAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (
                SqlServerConstraint.IsDuplicate(exception, "IX_CourseOfferings_CourseId_SemesterId"))
            {
                throw new DuplicateResourceException("A course offering for the specified course and semester already exists.");
            }
        }

        public async Task<bool> ExistsForCourseAndSemesterAsync(int courseId, int semesterId, int? excludeId, CancellationToken cancellationToken)
        {
            return await _context.CourseOfferings
                .AnyAsync(co =>
                    co.CourseId == courseId &&
                    co.SemesterId == semesterId &&
                    (!excludeId.HasValue || co.Id != excludeId.Value),
                    cancellationToken);
        }

      
        
    }

  
}
