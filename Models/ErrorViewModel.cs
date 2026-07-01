namespace LibraryValsoft.Models
{
    /// <summary>
    /// View model used by the shared error page to present trace information safely.
    /// </summary>
    public class ErrorViewModel
    {
        /// <summary>
        /// Correlation identifier that helps developers trace a specific failed request.
        /// </summary>
        public string? RequestId { get; set; }

        /// <summary>
        /// Indicates whether a request identifier is available for display.
        /// </summary>
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
