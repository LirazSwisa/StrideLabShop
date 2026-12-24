using Microsoft.AspNetCore.Identity;
using StrideLabShop.Models;

namespace StrideLabShop.Data;

// Creates the database and fills it with demo data the first time the app runs.
// To start fresh: stop the app, delete stridelab.db, and run again.
public static class DbInitializer
{
    public static void Initialize(AppDbContext context)
    {
        // Creates the database file and tables if they don't exist yet.
        // Note: it does NOT update existing tables when the models change.
        context.Database.EnsureCreated();

        if (context.Categories.Any())
        {
            return; // Already seeded.
        }

        var products = CreateProducts();
        ApplyDiscounts(products);

        var admin = CreateUser("StrideLab Admin", "admin@stridelab.com", "Admin123!", "050-555-0100", "Admin");
        var noa = CreateUser("Noa Levi", "noa.levi@example.com", "User123!", "052-555-0111", "Customer");
        var omer = CreateUser("Omer Cohen", "omer.cohen@example.com", "User123!", "054-555-0122", "Customer");

        // Adding a product also adds its Category, and adding an order also adds its OrderItems,
        // because EF follows navigation properties.
        context.Products.AddRange(products);
        context.Users.AddRange(admin, noa, omer);
        context.Orders.AddRange(CreateOrders(products, noa, omer));

        // A single SaveChanges is one transaction: either everything is seeded or nothing is.
        context.SaveChanges();
    }

    private static List<Product> CreateProducts()
    {
        var shoes = new Category
        {
            Name = "Running Shoes",
            Description = "Daily trainers, race-day shoes and trail runners for every distance."
        };
        var watches = new Category
        {
            Name = "GPS Watches & Trackers",
            Description = "Track pace, heart rate, training load and recovery."
        };
        var apparel = new Category
        {
            Name = "Running Apparel",
            Description = "Lightweight, breathable layers for hot days, cold mornings and rain."
        };
        var recovery = new Category
        {
            Name = "Fitness & Recovery Gear",
            Description = "Massage, mobility, strength and hydration essentials."
        };

        return new List<Product>
        {
            // ---------- Running Shoes ----------
            NewProduct(shoes, "Brooks Ghost 16", 499.00m, 34, "brooks-ghost-16",
                "A dependable neutral daily trainer with soft, smooth cushioning for easy runs and long weekday miles.",
                """
                Weight: 269 g (men's US 9)
                Heel drop: 12 mm
                Cushioning: Nitrogen-infused DNA LOFT v3 foam
                Support: Neutral
                Upper: Engineered air mesh
                Outsole: RoadTack rubber
                Best for: Daily road running
                """),
            NewProduct(shoes, "Nike Pegasus 41", 489.00m, 42, "nike-pegasus-41",
                "A responsive all-rounder that handles easy runs, tempo sessions and everything in between.",
                """
                Weight: 281 g (men's US 9)
                Heel drop: 10 mm
                Cushioning: ReactX foam midsole with forefoot and heel Air Zoom units
                Support: Neutral
                Upper: Engineered mesh
                Outsole: Waffle-inspired rubber
                Best for: Daily road running and tempo runs
                """),
            NewProduct(shoes, "ASICS Gel-Nimbus 26", 559.00m, 21, "asics-gel-nimbus-26",
                "Plush maximum cushioning with a stable platform, made for long, comfortable distance runs.",
                """
                Weight: 304 g (men's US 9)
                Heel drop: 8 mm
                Cushioning: FF BLAST PLUS ECO foam with PureGEL in the heel
                Support: Neutral
                Upper: Engineered knit
                Outsole: ASICSGRIP and AHAR PLUS rubber
                Best for: Long runs and recovery days
                """),
            NewProduct(shoes, "Hoka Clifton 9", 519.00m, 27, "hoka-clifton-9",
                "Light on the foot yet highly cushioned, with a rocker shape that keeps your stride rolling forward.",
                """
                Weight: 248 g (men's US 9)
                Heel drop: 5 mm
                Cushioning: Compression-molded EVA foam
                Support: Neutral
                Upper: Engineered knit
                Outsole: Durabrasion rubber
                Best for: Easy runs, walking and all-day comfort
                """),
            NewProduct(shoes, "Saucony Endorphin Speed 4", 599.00m, 15, "saucony-endorphin-speed-4",
                "A versatile speed shoe with a flexible nylon plate for intervals, tempo runs and race day.",
                """
                Weight: 233 g (men's US 9)
                Heel drop: 8 mm
                Cushioning: PWRRUN PB (PEBA-based) foam
                Plate: Winged nylon plate
                Support: Neutral
                Upper: Engineered mesh
                Best for: Tempo runs, intervals and racing
                """),
            NewProduct(shoes, "New Balance Fresh Foam X 1080v13", 579.00m, 18, "new-balance-1080v13",
                "A premium, ultra-soft trainer that smooths out every mile from short jogs to marathon training.",
                """
                Weight: 262 g (men's US 9)
                Heel drop: 6 mm
                Cushioning: Dual-layer Fresh Foam X
                Support: Neutral
                Upper: Engineered mesh
                Outsole: Blown rubber
                Best for: High-mileage road training
                """),
            NewProduct(shoes, "adidas Adizero Adios Pro 3", 879.00m, 0, "adidas-adizero-adios-pro-3",
                "An elite marathon racer with energy-returning foam and carbon-infused rods for chasing personal bests.",
                """
                Weight: 215 g (men's US 9)
                Heel drop: 6.5 mm
                Cushioning: Dual-layer Lightstrike Pro foam
                Plate: Carbon-infused EnergyRods 2.0
                Upper: Lightweight mesh
                Outsole: Continental rubber
                Best for: Half marathon and marathon racing
                """),
            NewProduct(shoes, "Salomon Speedcross 6", 509.00m, 12, "salomon-speedcross-6",
                "An aggressive trail shoe with deep lugs that bite into mud, soft ground and steep descents.",
                """
                Weight: 298 g (men's US 9)
                Heel drop: 10 mm
                Cushioning: EnergyCell+ EVA foam
                Lug depth: 5 mm
                Upper: Anti-debris mesh with Quicklace system
                Outsole: Mud Contagrip rubber
                Best for: Soft and muddy trails
                """),

            // ---------- GPS Watches & Trackers ----------
            NewProduct(watches, "Garmin Forerunner 265", 1599.00m, 14, "garmin-forerunner-265",
                "A bright AMOLED running watch with training readiness, daily suggested workouts and accurate multi-band GPS.",
                """
                Display: 1.3 inch AMOLED touchscreen
                Battery life: Up to 13 days (smartwatch), up to 20 hours (GPS)
                Waterproof rating: 5 ATM (50 m)
                Weight: 47 g
                GPS: Multi-band GNSS with SatIQ
                Sensors: Wrist heart rate, Pulse Ox, barometric altimeter
                Materials: Fiber-reinforced polymer case, Gorilla Glass 3, silicone strap
                """),
            NewProduct(watches, "Garmin Forerunner 55", 699.00m, 25, "garmin-forerunner-55",
                "An easy-to-use GPS watch for new runners, with pace guidance and suggested workouts.",
                """
                Display: 1.04 inch sunlight-visible MIP
                Battery life: Up to 14 days (smartwatch), up to 20 hours (GPS)
                Waterproof rating: 5 ATM (50 m)
                Weight: 37 g
                GPS: GPS, GLONASS, Galileo
                Sensors: Wrist heart rate, accelerometer
                Materials: Fiber-reinforced polymer case, silicone strap
                """),
            NewProduct(watches, "COROS PACE 3", 799.00m, 19, "coros-pace-3",
                "A featherweight training watch with dual-frequency GPS and outstanding battery life for its size.",
                """
                Display: 1.2 inch always-on memory LCD touchscreen
                Battery life: Up to 24 days (daily use), up to 38 hours (GPS)
                Waterproof rating: 5 ATM (50 m)
                Weight: 30 g (nylon strap)
                GPS: Dual-frequency, five satellite systems
                Sensors: Wrist heart rate, SpO2, barometric altimeter
                Materials: Fiber-reinforced polymer case, mineral glass
                """),
            NewProduct(watches, "Polar Pacer Pro", 1049.00m, 11, "polar-pacer-pro",
                "A lightweight running watch focused on performance tests, running power and recovery tracking.",
                """
                Display: 1.2 inch MIP color display
                Battery life: Up to 7 days (smartwatch), up to 35 hours (GPS)
                Waterproof rating: WR50 (50 m)
                Weight: 41 g
                GPS: GPS, GLONASS, Galileo, QZSS
                Sensors: Precision Prime heart rate, barometer, compass
                Materials: Aluminum bezel, Gorilla Glass 3, silicone strap
                """),
            NewProduct(watches, "Suunto Race", 1579.00m, 0, "suunto-race",
                "A rugged adventure watch with a large AMOLED screen, offline maps and long-lasting GPS tracking.",
                """
                Display: 1.43 inch AMOLED touchscreen
                Battery life: Up to 26 days (daily use), up to 40 hours (dual-band GPS)
                Waterproof rating: 100 m
                Weight: 83 g
                GPS: Dual-band, five satellite systems
                Maps: Free offline outdoor maps
                Materials: Stainless steel bezel, sapphire crystal, silicone strap
                """),
            NewProduct(watches, "Fitbit Charge 6", 559.00m, 30, "fitbit-charge-6",
                "A slim fitness band that tracks workouts, sleep, stress and heart rate around the clock.",
                """
                Display: 1.04 inch AMOLED touchscreen
                Battery life: Up to 7 days
                Waterproof rating: 50 m
                GPS: Built-in GPS and GLONASS
                Sensors: Optical heart rate, SpO2, ECG, skin temperature
                Materials: Aluminum case, Gorilla Glass 3, silicone band
                Compatibility: Android and iOS
                """),

            // ---------- Running Apparel ----------
            NewProduct(apparel, "Nike Dri-FIT Miler Running Top", 139.00m, 48, "nike-dri-fit-miler-top",
                "A soft, sweat-wicking short-sleeve top that keeps you dry on everyday runs.",
                """
                Material: 100% recycled polyester
                Technology: Dri-FIT moisture wicking
                Fit: Standard
                Features: Reflective details, breathable back panel
                Best for: Warm and mild weather
                Care: Machine wash cold
                """),
            NewProduct(apparel, "Under Armour Launch 7-Inch Shorts", 139.00m, 36, "under-armour-launch-shorts",
                "Lightweight woven running shorts with a built-in brief and secure pockets.",
                """
                Material: Stretch-woven polyester and elastane
                Inseam: 7 inch (18 cm)
                Liner: Built-in mesh brief
                Pockets: Two hand pockets, one zip pocket
                Features: Mesh side panels, reflective details
                Care: Machine wash cold
                """),
            NewProduct(apparel, "Patagonia Houdini Jacket", 379.00m, 16, "patagonia-houdini-jacket",
                "An ultralight wind jacket that packs into its own chest pocket, ready for changing weather.",
                """
                Material: 100% recycled nylon ripstop
                Weight: 105 g
                Weather protection: Wind-resistant with water-repellent finish (not waterproof)
                Hood: Single-pull adjustable
                Packability: Stuffs into chest pocket
                Best for: Windy runs and light drizzle
                """),
            NewProduct(apparel, "lululemon Fast and Free High-Rise Tight 25-Inch", 449.00m, 22, "lululemon-fast-and-free-tight",
                "Barely-there running tights with a high-rise waist and plenty of pocket space.",
                """
                Material: Nulux (nylon and Lycra elastane)
                Inseam: 25 inch (63.5 cm)
                Rise: High
                Pockets: Side drop-in pockets and waistband pockets
                Features: Sweat-wicking, quick-drying, reflective details
                Care: Machine wash cold, do not tumble dry
                """),
            NewProduct(apparel, "Balega Hidden Comfort Running Socks", 59.00m, 60, "balega-hidden-comfort-socks",
                "Deeply cushioned no-show socks with a seamless toe to help prevent blisters.",
                """
                Material: Drynamix polyester, nylon and elastane blend
                Height: No-show with heel tab
                Cushioning: High-volume plush
                Toe: Hand-linked seamless
                Quantity: 1 pair
                Care: Machine wash warm
                """),
            NewProduct(apparel, "Smartwool Classic Thermal Merino Crew", 389.00m, 13, "smartwool-thermal-merino-crew",
                "A warm merino base layer that regulates temperature and resists odor on cold-weather runs.",
                """
                Material: 100% merino wool
                Fabric weight: 250 g/m2
                Fit: Slim, next-to-skin
                Features: Flatlock seams, natural odor resistance
                Best for: Cold weather and winter layering
                Care: Machine wash gentle, tumble dry low
                """),
            NewProduct(apparel, "Ciele GOCap Running Cap", 159.00m, 28, "ciele-gocap",
                "A soft, packable running cap that blocks the sun and dries quickly between runs.",
                """
                Material: COOLwick recycled polyester
                Sun protection: UPF 40+
                Brim: Soft, pliable
                Fit: One size, adjustable strap
                Features: Reflective details, packable
                Care: Machine washable
                """),

            // ---------- Fitness & Recovery Gear ----------
            NewProduct(recovery, "Theragun Relief", 559.00m, 20, "theragun-relief",
                "A simple, quiet massage gun designed for everyday aches and post-run tightness.",
                """
                Speeds: 3 (1750, 2100 and 2400 PPM)
                Amplitude: 10 mm
                Battery life: Up to 120 minutes
                Attachments: Standard Ball, Dampener, Thumb
                Weight: 0.6 kg
                Charging: USB-C
                """),
            NewProduct(recovery, "Hyperice Hypervolt 2", 799.00m, 1, "hyperice-hypervolt-2",
                "A powerful percussion massager with a quiet motor for deep relief before and after training.",
                """
                Speeds: 3 (up to 2700 PPM)
                Battery life: Up to 3 hours
                Attachments: 5 interchangeable heads
                Weight: 0.8 kg
                Technology: QuietGlide motor, pressure sensor
                Connectivity: Bluetooth, Hyperice app
                """),
            NewProduct(recovery, "TriggerPoint GRID Foam Roller", 129.00m, 40, "triggerpoint-grid-foam-roller",
                "A firm, multi-density foam roller that releases tight calves, quads and IT bands.",
                """
                Dimensions: 33 cm x 14 cm
                Material: EVA foam over a hollow plastic core
                Density: Firm, multi-density surface
                Maximum load: 225 kg
                Weight: 0.6 kg
                Best for: Self-massage and mobility work
                """),
            NewProduct(recovery, "TheraBand Resistance Bands Set", 69.00m, 55, "theraband-resistance-bands",
                "Three progressive resistance bands for runner strength work, warm-ups and rehab.",
                """
                Quantity: 3 bands (light, medium, heavy)
                Length: 1.5 m each
                Material: Natural rubber latex
                Resistance: Color-coded progressive levels
                Best for: Hip and glute activation, rehab
                Warning: Contains latex
                """),
            NewProduct(recovery, "Nathan SpeedDraw Plus Insulated Flask", 139.00m, 24, "nathan-speeddraw-plus",
                "A handheld insulated bottle with an adjustable strap and a zip pocket for phone and gels.",
                """
                Capacity: 532 ml (18 oz)
                Insulation: Double-wall
                Materials: BPA-free plastic, breathable mesh hand strap
                Pocket: Expandable zip pocket
                Valve: Race Cap with bite-top
                Features: Reflective details
                """),
            NewProduct(recovery, "FlipBelt Classic Running Belt", 109.00m, 33, "flipbelt-classic",
                "A bounce-free tubular belt that carries your phone, keys and gels close to your waist.",
                """
                Material: Polyester and spandex blend
                Closure: None, pull-on design
                Pockets: Tubular waistband with multiple openings
                Fits: Most large smartphones
                Features: Internal key hook, reversible
                Care: Machine washable
                """),
            NewProduct(recovery, "Manduka PRO Yoga Mat 6mm", 479.00m, 9, "manduka-pro-yoga-mat",
                "A dense, long-lasting mat with superior joint support for stretching, core work and yoga.",
                """
                Thickness: 6 mm
                Dimensions: 180 cm x 66 cm
                Weight: 3.4 kg
                Material: PVC, OEKO-TEX certified
                Surface: Closed-cell, sweat does not soak in
                Best for: Stretching, yoga and core training
                """)
        };
    }

    private static void ApplyDiscounts(List<Product> products)
    {
        // Starts at midnight today (UTC) and runs for 5 days, within the shop's 7-day maximum.
        var start = DateTime.UtcNow.Date;
        var end = start.AddDays(5);

        var discountPrices = new Dictionary<string, decimal>
        {
            ["Brooks Ghost 16"] = 399.00m,
            ["Hoka Clifton 9"] = 419.00m,
            ["Garmin Forerunner 265"] = 1349.00m,
            ["Patagonia Houdini Jacket"] = 299.00m,
            ["Theragun Relief"] = 449.00m
        };

        foreach (var (name, discountPrice) in discountPrices)
        {
            var product = products.Single(p => p.Name == name);
            product.DiscountPrice = discountPrice;
            product.DiscountStartDate = start;
            product.DiscountEndDate = end;
        }
    }

    private static List<Order> CreateOrders(List<Product> products, User noa, User omer)
    {
        Product Find(string name) => products.Single(p => p.Name == name);

        return new List<Order>
        {
            NewOrder(noa, daysAgo: 30, status: "Delivered",
                (Find("Brooks Ghost 16"), 1),
                (Find("Balega Hidden Comfort Running Socks"), 3),
                (Find("FlipBelt Classic Running Belt"), 1)),
            NewOrder(omer, daysAgo: 16, status: "Delivered",
                (Find("Garmin Forerunner 265"), 1),
                (Find("Balega Hidden Comfort Running Socks"), 2),
                (Find("TriggerPoint GRID Foam Roller"), 1)),
            NewOrder(noa, daysAgo: 4, status: "Shipped",
                (Find("Nike Dri-FIT Miler Running Top"), 2),
                (Find("TriggerPoint GRID Foam Roller"), 1),
                (Find("Theragun Relief"), 1))
        };
    }

    // ---------- Small helpers that keep the data above readable ----------

    private static Product NewProduct(Category category, string name, decimal price, int stock,
        string imageName, string description, string specifications)
    {
        return new Product
        {
            Category = category,
            Name = name,
            Price = price,
            StockQuantity = stock,
            ImageUrl = $"/images/products/{imageName}.svg",
            Description = description,
            Specifications = specifications
        };
    }

    private static User CreateUser(string fullName, string email, string password, string phone, string role)
    {
        var user = new User
        {
            FullName = fullName,
            Email = email,
            Phone = phone,
            Role = role
        };

        // Salted one-way hash: the original password can't be read back from the database.
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        return user;
    }

    private static Order NewOrder(User user, int daysAgo, string status,
        params (Product Product, int Quantity)[] lines)
    {
        // These orders were placed before today's discounts started, so they use the regular price.
        var items = lines.Select(line => new OrderItem
        {
            Product = line.Product,
            Quantity = line.Quantity,
            UnitPriceAtPurchase = line.Product.Price
        }).ToList();

        return new Order
        {
            User = user,
            OrderDate = DateTime.UtcNow.AddDays(-daysAgo),
            Status = status,
            PaymentStatus = "Paid",
            CheckoutToken = Guid.NewGuid().ToString(),
            OrderItems = items,
            TotalAmount = items.Sum(item => item.UnitPriceAtPurchase * item.Quantity)
        };
    }
}
