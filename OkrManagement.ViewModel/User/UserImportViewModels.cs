namespace OkrManagement.ViewModel.User
{
    /// <summary>One problem with one cell of an uploaded user list.</summary>
    public class UserImportErrorViewModel
    {
        /// <summary>The spreadsheet row, as Excel numbers it (the header is row 1). 0 for the file as a whole.</summary>
        public int Row { get; set; }

        /// <summary>The column heading the problem is under, or empty for the whole row or file.</summary>
        public string Column { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;
    }

    /// <summary>What an upload did, or would do when it was only checked.</summary>
    public class UserImportResultViewModel
    {
        /// <summary>True when the file was only checked and nothing was saved.</summary>
        public bool DryRun { get; set; }

        /// <summary>Filled rows read from the file.</summary>
        public int RowCount { get; set; }

        /// <summary>Users created. Zero whenever there is an error: a file goes in whole or not at all.</summary>
        public int CreatedCount { get; set; }

        /// <summary>Invitations queued for sending; each new user gets a link to choose a password.</summary>
        public int InvitedCount { get; set; }

        public List<UserImportErrorViewModel> Errors { get; set; } = [];
    }
}
