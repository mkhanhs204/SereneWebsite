using BusinessObjects.Models;

namespace SereneWebAPI.ViewModels
{
    public class ProfileViewModel
    {
        public User User { get; set; } = null!;

        public UserBodyMeasurementViewModel BodyMeasurement { get; set; } = new();
    }
}
