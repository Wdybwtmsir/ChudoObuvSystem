namespace ChudoObuvApp.Models
{
    public class UserAccount
    {
        public int UserId { get; set; }

        public string LastName { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public string MiddleName { get; set; } = string.Empty;

        public string Login { get; set; } = string.Empty;

        public int RoleId { get; set; }

        public string RoleName { get; set; } = string.Empty;

        public UserRoleType RoleType { get; set; }

        public string FullName
        {
            get
            {
                string fullName = $"{LastName} {FirstName} {MiddleName}".Trim();
                return fullName;
            }
        }

        public string DisplayWithRole
        {
            get
            {
                return $"{FullName} ({RoleName})";
            }
        }

        public override string ToString()
        {
            return DisplayWithRole;
        }
    }
}
