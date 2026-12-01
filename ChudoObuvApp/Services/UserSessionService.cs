using ChudoObuvApp.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ChudoObuvApp.Services
{
    public partial class UserSessionService : ObservableObject
    {
        [ObservableProperty]
        private UserAccount? _currentUser;

        public bool IsAuthenticated
        {
            get
            {
                return CurrentUser != null;
            }
        }

        public bool CanFilterAndOrder
        {
            get
            {
                return IsAuthenticated;
            }
        }

        public bool CanManageOrders
        {
            get
            {
                if (CurrentUser == null)
                {
                    return false;
                }

                return CurrentUser.RoleType == UserRoleType.Manager
                    || CurrentUser.RoleType == UserRoleType.Administrator;
            }
        }

        public bool CanEditOrders
        {
            get
            {
                if (CurrentUser == null)
                {
                    return false;
                }

                return CurrentUser.RoleType == UserRoleType.Administrator;
            }
        }

        public string HeaderUserFullName
        {
            get
            {
                if (CurrentUser == null)
                {
                    return "Гость";
                }

                return CurrentUser.FullName;
            }
        }

        public string HeaderUserRole
        {
            get
            {
                if (CurrentUser == null)
                {
                    return "Неавторизованный гость";
                }

                return CurrentUser.RoleName;
            }
        }

        public void SignIn(UserAccount user)
        {
            CurrentUser = user;
        }

        public void SignOut()
        {
            CurrentUser = null;
        }

        partial void OnCurrentUserChanged(UserAccount? value)
        {
            OnPropertyChanged(nameof(IsAuthenticated));
            OnPropertyChanged(nameof(CanFilterAndOrder));
            OnPropertyChanged(nameof(CanManageOrders));
            OnPropertyChanged(nameof(CanEditOrders));
            OnPropertyChanged(nameof(HeaderUserFullName));
            OnPropertyChanged(nameof(HeaderUserRole));
        }
    }
}
