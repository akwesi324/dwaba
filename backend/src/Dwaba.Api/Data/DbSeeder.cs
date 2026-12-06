using Dwaba.Api.Configuration;
using Dwaba.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Dwaba.Api.Data;

/// <summary>
/// Seeds all 16 regions of Ghana, an expanded crop catalogue, and a seed admin always; in
/// Development it also seeds verified farmers with produce listings across Ghana, plus a demo
/// buyer and driver so the marketplace is ready to explore.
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
        // All 16 official regions of Ghana with their regional capitals.
        (string Name, string District, double Lat, double Lng)[] seed =
        [
            ("Ahafo", "Goaso", 6.8036, -2.5172),
            ("Ashanti", "Kumasi", 6.6906, -1.6244),
            ("Bono", "Sunyani", 7.3349, -2.3123),
            ("Bono East", "Techiman", 7.5897, -1.9381),
            ("Central", "Cape Coast", 5.1053, -1.2466),
            ("Eastern", "Koforidua", 6.0941, -0.2591),
            ("Greater Accra", "Accra", 5.6037, -0.1870),
            ("North East", "Nalerigu", 10.5269, -0.3698),
            ("Northern", "Tamale", 9.4034, -0.8424),
            ("Oti", "Dambai", 8.0669, 0.1792),
            ("Savannah", "Damongo", 9.0842, -1.8186),
            ("Upper East", "Bolgatanga", 10.7856, -0.8514),
            ("Upper West", "Wa", 10.0601, -2.5099),
            ("Volta", "Ho", 6.6008, 0.4713),
            ("Western", "Sekondi-Takoradi", 4.9340, -1.7137),
            ("Western North", "Sefwi Wiawso", 6.2064, -2.4852),
        ];

        var existingNames = (await db.Regions.Select(r => r.Name).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = seed.Where(s => !existingNames.Contains(s.Name))
            .Select(s => new Region { Name = s.Name, District = s.District, Latitude = s.Lat, Longitude = s.Lng })
            .ToList();

        if (missing.Count > 0)
        {
            db.Regions.AddRange(missing);
            await db.SaveChangesAsync();
        }
        return await db.Regions.OrderBy(r => r.Name).ToListAsync();
    }

    private static async Task<Dictionary<string, Crop>> SeedCropsAsync(AppDbContext db)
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
            ("Pineapple", "pineapple", Unit.Crate, true, 7),
            ("Mango", "mango", Unit.Crate, true, 6),
            ("Watermelon", "watermelon", Unit.Piece, true, 10),
            ("Pawpaw", "pawpaw", Unit.Crate, true, 5),
            ("Orange", "orange", Unit.Bag, true, 14),
            ("Onion", "onion", Unit.Bag, false, 45),
            ("Cabbage", "cabbage", Unit.Sack, true, 7),
            ("Sweet Potato", "sweet-potato", Unit.Sack, false, 30),
            ("Groundnut", "groundnut", Unit.Sack, false, 180),
            ("Cowpea", "cowpea", Unit.Sack, false, 180),
            ("Soybean", "soybean", Unit.Sack, false, 180),
            ("Millet", "millet", Unit.Sack, false, 180),
            ("Sorghum", "sorghum", Unit.Sack, false, 180),
            ("Ginger", "ginger", Unit.Bag, false, 60),
        ];

        var existingSlugs = (await db.Crops.Select(c => c.Slug).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = seed.Where(s => !existingSlugs.Contains(s.Slug))
            .Select(s => new Crop
            {
                Name = s.Name, Slug = s.Slug, DefaultUnit = s.Unit, Perishable = s.Perishable, DefaultShelfLifeDays = s.Days
            })
            .ToList();

        if (missing.Count > 0)
        {
            db.Crops.AddRange(missing);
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
        var regionByName = regions.ToDictionary(r => r.Name, StringComparer.OrdinalIgnoreCase);
        Region getRegion(string name) => regionByName.TryGetValue(name, out var r) ? r : regions[0];

        (string Name, string Business, string Phone, string Crop, int Qty, long Price, string RegionName)[] farmers =
        [
            ("Yaa Serwaa", "Serwaa Farms", "+233200000301", "tomatoes", 40, 12000, "Ashanti"),
            ("Kwaku Boateng", "Boateng Produce", "+233200000302", "plantain", 60, 5000, "Eastern"),
            ("Abena Donkor", "Donkor Gardens", "+233200000303", "pepper", 30, 8000, "Greater Accra"),
            ("Kojo Antwi", "Antwi Farms", "+233200000304", "maize", 100, 30000, "Bono"),
            ("Afia Mensah", "Mensah Agro", "+233200000305", "yam", 80, 35000, "Bono East"),
            ("Ekow Essien", "Essien Orchards", "+233200000306", "pineapple", 55, 18000, "Central"),
            ("Alhassan Yakubu", "Savannah Grains", "+233200000307", "groundnut", 70, 42000, "Northern"),
            ("Atanga Akologo", "Bawku Fresh", "+233200000308", "onion", 45, 28000, "Upper East"),
            ("Kofi Dzokoto", "Volta Harvest", "+233200000309", "watermelon", 90, 4500, "Volta"),
            ("Ama Twumasi", "Ahafo Agro", "+233200000310", "ginger", 35, 25000, "Ahafo"),
        ];

        foreach (var f in farmers)
        {
            var r = getRegion(f.RegionName);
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
                Description = $"Fresh {crop.Name.ToLower()} from {r.District ?? r.Name}, {r.Name} Region.",
                Status = ListingStatus.Active, CreatedAt = now, UpdatedAt = now
            });
        }

        var ashanti = getRegion("Ashanti");
        db.Users.Add(new User { Phone = "+233200000400", Role = UserRole.Buyer, FullName = "Demo Buyer", BusinessName = "Kejetia Wholesale",
            RegionId = ashanti.Id, VerificationStatus = VerificationStatus.Approved, ConsentAt = now });
        db.Users.Add(new User { Phone = "+233200000500", Role = UserRole.Driver, FullName = "Demo Driver",
            RegionId = ashanti.Id, Latitude = ashanti.Latitude, Longitude = ashanti.Longitude,
            VerificationStatus = VerificationStatus.Approved, ConsentAt = now });

        await db.SaveChangesAsync();
    }
}
