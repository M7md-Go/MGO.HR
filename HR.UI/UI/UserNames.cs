using System;
using System.Collections.Generic;
using HR.BLL;
using HR.Helpers;

namespace HR.UI.UI
{
    /// <summary>
    /// Shared UserId-to-display-name resolver so grids that show who
    /// approved/edited/recorded a row display the user's name instead of the
    /// raw numeric id. The map is loaded once per session via
    /// UserBLL.GetUserDisplayNames (names only - no roles or permissions);
    /// unknown or deleted ids fall back to the number so nothing goes blank.
    /// </summary>
    internal static class UserNames
    {
        private static Dictionary<int, string> _map;

        public static string For(int? userId)
        {
            if (userId == null)
            {
                return "-";
            }
            if (_map == null)
            {
                try
                {
                    _map = UserBLL.GetUserDisplayNames();
                }
                catch (Exception unexpected)
                {
                    Logger.LogError(unexpected, "UserNames.For");
                    _map = new Dictionary<int, string>();
                }
            }
            string name;
            if (_map.TryGetValue(userId.Value, out name))
            {
                return name;
            }
            return userId.Value.ToString();
        }
    }
}
