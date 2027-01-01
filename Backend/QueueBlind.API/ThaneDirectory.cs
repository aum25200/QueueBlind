using QueueBlind.Domain;

namespace QueueBlind.API;
public static class ThaneDirectory
{
    public static Location[] Locations(Guid organizationId) =>
    [
        new() { OrganizationId = organizationId, Name = "Matoshree Gangubai Sambhaji Shinde Hospital",
            Address = "Near Vivian Honda Showroom, Sector 3, Shree Nagar, Thane West, Maharashtra 400604",
            Category = "Healthcare", Latitude = 19.189269, Longitude = 72.944692 },
        new() { OrganizationId = organizationId, Name = "Axis Bank - Wagle Estate Thane II",
            Address = "Ground Floor, Shops 6–8, Laxmi Residency, Opp. Datta Mandir, Wagle Estate, Thane West, Maharashtra 400604",
            Category = "Banking", Latitude = 19.1865, Longitude = 72.9551 },
        new() { OrganizationId = organizationId, Name = "ICICI Bank - Wagle Estate Centrum",
            Address = "Shop 3, Centrum IT Park, Opposite Wagle Estate Prabhag Samiti, Wagle Estate, Thane West, Maharashtra 400604",
            Category = "Banking", Latitude = 19.188574, Longitude = 72.954866 },
        new() { OrganizationId = organizationId, Name = "AU Small Finance Bank - Wagle Estate",
            Address = "Ground Floor, Shops 9 & 10, ACE Signature IT Park, Road 22, Wagle Estate, Thane, Maharashtra 400604",
            Category = "Banking", Latitude = 19.196142, Longitude = 72.949295 }
    ];
}
