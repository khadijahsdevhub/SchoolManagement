namespace SchoolManagementASPBackend.Exceptions
{
    public class DuplicateResourceException : Exception
    {
        public DuplicateResourceException(string message)
            : base(message)
        {
        }
    }
}