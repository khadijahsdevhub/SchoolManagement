namespace SchoolManagementASPBackend.Exceptions
{
    public class ResourceHasActiveRecords : Exception
    {
        public ResourceHasActiveRecords(string message)
            : base(message)
        {
        }
    }
}
