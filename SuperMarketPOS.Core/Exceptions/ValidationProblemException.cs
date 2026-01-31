namespace SuperMarketPOS.Core.Exceptions
{
    public class ValidationProblemException : Exception
    {
        public IDictionary<string, string[]> Errors { get; }

        public ValidationProblemException(string message, IDictionary<string, string[]> errors)
            : base(message)
        {
            Errors = errors ?? new Dictionary<string, string[]>();
        }

        public ValidationProblemException(IDictionary<string, string[]> errors)
            : base("One or more validation errors occurred.")
        {
            Errors = errors ?? new Dictionary<string, string[]>();
        }
    }
}
