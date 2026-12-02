using BrgyInformationSystem.Models;

namespace BrgyInformationSystem
{
    // Holds the logged-in user so any form can check who is using the app.
    public static class Session
    {
        public static User CurrentUser { get; set; }
    }
}
