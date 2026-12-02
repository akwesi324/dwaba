using Dwaba.Api.Configuration;
using Dwaba.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Dwaba.Api.Data;

/// <summary>
/// Seeds the Ashanti pilot regions and crop catalogue plus a seed admin always, and in Development a
/// few verified farmers with produce listings, a buyer and a driver so the marketplace isn't empty.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, bool isDevelopment)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var adminOpt = services.GetRequiredService<IOptions<AdminSeedOptions>>().Value;

        var regions = await SeedRegionsAsync(db);
        var crops = await SeedCropsAsync(db);
        await SeedAdminAsync(db, adminOpt);

        if (isDevelopment && !await db.Listings.AnyAsync())
            await SeedDemoAsync(db, regions, crops);
    }

    private static async Task<List<Region>> SeedRegionsAsync(AppDbContext db)
    {
        if (!await db.Regions.AnyAsync())
        {
            // Kumasi-area districts for the Ashanti pilot.
            (string Name, string District, double Lat, double Lng)[] seed =
            [
                ("Kumasi Central", "Kumasi Metropolitan", 6.6906, -1.6244),
                ("Asokwa", "Asokwa", 6.6700, -1.6000),
                ("Ejisu", "Ejisu", 6.7333, -1.4667),
                ("Offinso", "Offinso North", 6.9000, -1.6500),
                ("Mampong", "Mampong", 7.0640, -1.4000),
                ("Bekwai", "Bekwai", 6.4500, -1.5800),
            ];
            db.Regions.AddRange(seed.Select(s => new Region { Name = s.Name, District = s.District, Latitude = s.Lat, Longitude = s.Lng }));
            await db.SaveChangesAsync();
        }
        return await db.Regions.ToListAsync();
    }

    private static async Task<Dictionary<string, Crop>> SeedCropsAsync(AppDbContext db)
    {
        if (!await db.Crops.AnyAsync())
        {
            // (name, slug, unit, perishable, shelf-life days)
            (string Name, string Slug, Unit Unit, bool Perishable, int Days)[] seed =
            [
                ("Tomatoes", "tomatoes", Unit.Crate, true, 5),
                ("Plantain", "plantain", Unit.Bunch, true, 7),
                ("Pepper", "pepper", Unit.Bag, true, 6),
                ("Garden eggs", "garden-eggs", Unit.Bag, true, 7),
                ("Okro", "okro", Unit.Bag, true, 4),
                ("Maize", "maize", Unit.Sack, false, 180),
                ("Cassava", "cassava", Unit.Sack, false, 30),
                ("Yam", "yam", Unit.Sack, false, 90),
                ("Cocoyam", "cocoyam", Unit.Sack, false, 30),
                ("Rice (paddy)", "rice-paddy", Unit.Sack, false, 180),
            ];
            db.Crops.AddRange(seed.Select(s => new Crop
            {
                Name = s.Name, Slug = s.Slug, DefaultUnit = s.Unit, Perishable = s.Perishable, DefaultShelfLifeDays = s.Days
            }));
            await db.SaveChangesAsync();
        }
        return await db.Crops.ToDictionaryAsync(c => c.Slug);
    }

    private static async Task SeedAdminAsync(AppDbContext db, AdminSeedOptions opt)
    {
        if (await db.Users.AnyAsync(u => u.Role == UserRole.Admin)) return;
        db.Users.Add(new User
        {
            Phone = opt.SeedPhone, Role = UserRole.Admin, FullName = opt.SeedName,
            VerificationStatus = VerificationStatus.Approved, ConsentAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedDemoAsync(AppDbContext db, List<Region> regions, Dictionary<string, Crop> crops)
    {
        var now = DateTimeOffset.UtcNow;
        var rng = new Random(11);
        Region region(int i) => regions[i % regions.Count];

        (string Name, string Business, string Phone, string Crop, int Qty, long Price, int i)[] farmers =
        [
            ("Yaa Serwaa", "Serwaa Farms", "+233200000301", "tomatoes", 40, 12000, 0),
            ("Kwaku Boateng", "Boateng Produce", "+233200000302", "plantain", 60, 5000, 1),
            ("Abena Donkor", "Donkor Gardens", "+233200000303", "pepper", 30, 8000, 2),
            ("Kojo Antwi", "Antwi Farms", "+233200000304", "maize", 100, 30000, 3),
            ("Afia Mensah", "Mensah Agro", "+233200000305", "garden-eggs", 25, 6000, 4),
        ];

        foreach (var f in farmers)
        {
            var r = region(f.i);
            var user = new User
            {
                Phone = f.Phone, Role = UserRole.Farmer, FullName = f.Name, BusinessName = f.Business,
                RegionId = r.Id, Latitude = r.Latitude, Longitude = r.Longitude,
                VerificationStatus = VerificationStatus.Approved, ConsentAt = now, CreatedAt = now
            };
            db.Users.Add(user);
            var crop = crops[f.Crop];
            db.Listings.Add(new Listing
            {
                Farmer = user, CropId = crop.Id, Unit = crop.DefaultUnit, QuantityAvailable = f.Qty,
                PricePerUnitMinor = f.Price, HarvestDate = now.AddDays(-rng.Next(0, 3)),
                ShelfLifeDays = crop.DefaultShelfLifeDays, RegionId = r.Id,
                Latitude = r.Latitude + (rng.NextDouble() - 0.5) * 0.03,
                Longitude = r.Longitude + (rng.NextDouble() - 0.5) * 0.03,
                Description = $"Fresh {crop.Name.ToLower()} from {r.Name}.",
                Status = ListingStatus.Active, CreatedAt = now, UpdatedAt = now
            });
        }

        var bk = region(0);
        db.Users.Add(new User { Phone = "+233200000400", Role = UserRole.Buyer, FullName = "Demo Buyer", BusinessName = "Kejetia Wholesale",
            RegionId = bk.Id, VerificationStatus = VerificationStatus.Approved, ConsentAt = now });
        db.Users.Add(new User { Phone = "+233200000500", Role = UserRole.Driver, FullName = "Demo Driver",
            RegionId = bk.Id, Latitude = bk.Latitude, Longitude = bk.Longitude,
            VerificationStatus = VerificationStatus.Approved, ConsentAt = now });

        await db.SaveChangesAsync();
    }
}
