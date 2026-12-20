namespace Wall.Core.Models;

public sealed class WallpaperCategory
{
    public required string Id { get; init; }
    public required string TitleFa { get; init; }
    public required string TitleEn { get; init; }
    public required string Query { get; init; }
    public required string Accent { get; init; }
    public string Description { get; init; } = "";
    public string DescriptionEn { get; init; } = "";
    public bool Hidden { get; init; }
}

public static class CategoryCatalog
{
    public static IReadOnlyList<WallpaperCategory> All { get; } =
    [
        C("nature", "طبیعت", "Nature", "nature landscape", "#3DDC97", "جنگل، دریاچه و چشم‌اندازهای طبیعی", "Forests, lakes, and natural landscapes"),
        C("sports", "ورزش", "Sports", "sports stadium", "#FFB020", "ورزشگاه، مسابقه و حرکت", "Stadiums, races, and motion"),
        C("running", "دویدن", "Running", "running runner trail", "#FF6B6B", "دویدن در جاده، پیست و طبیعت", "Road, track, and trail running"),
        C("mountains", "کوهستان", "Mountains & Hiking", "mountain hiking alpine", "#7AA2FF", "قله، مسیر کوهنوردی و طبیعت‌گردی", "Peaks, trails, and hiking"),
        C("architecture", "معماری و شهر", "Architecture & Cities", "architecture city skyline", "#C084FC", "ساختمان، خیابان و افق شهری", "Buildings, streets, and skylines"),
        C("space", "فضا", "Space", "space galaxy nebula", "#60A5FA", "کهکشان، سیاره و آسمان شب", "Galaxies, planets, and night sky"),
        C("cars", "خودرو", "Cars", "car automotive", "#F97316", "خودروهای اسپرت و کلاسیک", "Sports and classic cars"),
        C("technology", "تکنولوژی", "Technology", "technology computer circuit", "#22D3EE", "سخت‌افزار، کد و دنیای دیجیتال", "Hardware, code, and digital worlds"),
        C("minimal", "مینیمال", "Minimal", "minimal simple clean", "#94A3B8", "ترکیب‌بندی خلوت و رنگ‌های ساده", "Clean layouts and simple color"),
        C("animals", "حیوانات", "Animals", "wildlife animal", "#FBBF24", "حیات وحش و حیوانات", "Wildlife and animals"),
        C("art", "هنری", "Art", "digital art painting", "#FB7185", "نقاشی، تصویرسازی و آثار هنری", "Painting, illustration, and artwork"),
        C("ocean", "اقیانوس", "Ocean", "ocean sea waves", "#38BDF8", "موج، ساحل و عمق دریا", "Waves, shores, and deep sea"),
        C("forest", "جنگل", "Forest", "forest trees mist", "#34D399", "درخت، مه و مسیر جنگلی", "Trees, mist, and forest paths"),
        C("desert", "کویر", "Desert", "desert dunes sand", "#F59E0B", "تپه‌های شنی و افق کویر", "Dunes and desert horizons"),
        C("nightcity", "شهر شب", "Night City", "city night neon street", "#818CF8", "خیابان شب و نورهای شهری", "Night streets and city lights"),
        C("rain", "باران", "Rain", "rain wet street window", "#60A5FA", "باران، پنجره و خیابان خیس", "Rain, windows, and wet streets"),
        C("winter", "زمستان", "Winter", "winter snow landscape", "#E0F2FE", "برف، یخ و منظره سرد", "Snow, ice, and cold landscapes"),
        C("autumn", "پاییز", "Autumn", "autumn leaves forest", "#FB923C", "برگ‌های پاییزی و رنگ گرم", "Autumn leaves and warm color"),
        C("spring", "بهار", "Spring", "spring blossom flowers", "#F9A8D4", "شکوفه و طبیعت بهاری", "Blossoms and spring nature"),
        C("flowers", "گل‌ها", "Flowers", "flowers garden macro", "#F472B6", "گل، باغ و نمای نزدیک", "Flowers, gardens, and close views"),
        C("birds", "پرندگان", "Birds", "bird wildlife flying", "#A3E635", "پرواز و پرندگان وحشی", "Flight and wild birds"),
        C("cats", "گربه", "Cats", "cat kitten portrait", "#FDBA74", "گربه و نماهای آرام", "Cats and calm portraits"),
        C("dogs", "سگ", "Dogs", "dog puppy outdoor", "#FCD34D", "سگ در طبیعت و خانه", "Dogs outdoors and at home"),
        C("fantasy", "فانتزی", "Fantasy", "fantasy landscape castle", "#C4B5FD", "دنیای خیالی و قلعه‌ها", "Imaginary worlds and castles"),
        C("cyberpunk", "سایبرپانک", "Cyberpunk", "cyberpunk neon city", "#E879F9", "شهر نئونی و آینده تاریک", "Neon cities and dark futures"),
        C("abstract", "انتزاعی", "Abstract", "abstract color texture", "#67E8F9", "رنگ، بافت و فرم آزاد", "Color, texture, and free form"),
        C("sunset", "غروب", "Sunset", "sunset sunrise sky", "#FB7185", "غروب، طلوع و آسمان رنگی", "Sunsets, sunrises, and colored skies"),
        C("beach", "ساحل", "Beach", "beach tropical coast", "#2DD4BF", "ساحل، نخل و آب فیروزه‌ای", "Shores, palms, and turquoise water"),
        C("waterfall", "آبشار", "Waterfall", "waterfall river rocks", "#22D3EE", "آبشار و رودخانه کوهستانی", "Waterfalls and mountain rivers"),
        C("aurora", "شفق", "Aurora", "aurora borealis night", "#4ADE80", "شفق قطبی و آسمان شب", "Northern lights and night sky"),
        C("japan", "ژاپن", "Japan", "japan temple street lantern", "#F87171", "معبد، فانوس و خیابان ژاپنی", "Temples, lanterns, and Japanese streets"),
        C("gaming", "گیمینگ", "Gaming", "gaming setup neon desk", "#A78BFA", "میز بازی و نورپردازی", "Gaming desks and lighting"),
        C("motorcycle", "موتور", "Motorcycle", "motorcycle bike road", "#F97316", "موتورسیکلت و جاده", "Motorcycles and open roads"),
        C("aircraft", "هواپیما", "Aircraft", "airplane aviation sky", "#93C5FD", "پرواز و آسمان", "Flight and open sky"),
        C("underwater", "زیر آب", "Underwater", "underwater coral reef", "#06B6D4", "صخره مرجانی و دنیای زیر آب", "Coral reefs and underwater worlds"),
        C("clouds", "ابرها", "Clouds", "clouds sky aerial", "#CBD5E1", "ابر، مه و نمای هوایی", "Clouds, fog, and aerial views"),
        C("cozy", "دنج", "Cozy", "cozy room cabin fireplace", "#FDBA74", "اتاق گرم، کلبه و شومینه", "Warm rooms, cabins, and fireplaces"),
        C("library", "کتابخانه", "Library", "library books shelves", "#D6D3D1", "قفسه کتاب و فضای مطالعه", "Bookshelves and reading rooms"),
        C("coffee", "کافه", "Cafe", "coffee cafe interior", "#D6A36A", "کافه، فنجان و فضای گرم", "Cafes, cups, and warm interiors"),
        C("trains", "قطار", "Trains", "train railway station", "#94A3B8", "قطار، ریل و ایستگاه", "Trains, rails, and stations"),
        C("volcano", "آتشفشان", "Volcano", "volcano lava eruption", "#F97316", "گدازه و کوه آتشفشانی", "Lava and volcanic peaks"),
        C("cave", "غار", "Cave", "cave cavern rocks", "#64748B", "غار و صخره‌های زیرزمینی", "Caves and underground rock"),
        C("moon", "ماه", "Moon", "moon night sky", "#CBD5E1", "ماه و آسمان شب", "The moon and night sky"),
        C("planets", "سیاره‌ها", "Planets", "planet solar system", "#818CF8", "سیاره و منظومه شمسی", "Planets and the solar system"),
        C("bridges", "پل", "Bridges", "bridge architecture night", "#60A5FA", "پل، سازه و نور شب", "Bridges, structure, and night lights"),
        C("lakes", "دریاچه", "Lakes", "lake mountain reflection", "#38BDF8", "دریاچه و بازتاب کوه", "Lakes and mountain reflections"),
        C("rivers", "رودخانه", "Rivers", "river valley landscape", "#22D3EE", "رودخانه و دره", "Rivers and valleys"),
        C("lighthouse", "فانوس دریایی", "Lighthouse", "lighthouse coast storm", "#F8FAFC", "فانوس دریایی و ساحل", "Lighthouses and coasts"),
        C("castles", "قلعه", "Castles", "castle medieval landscape", "#A78BFA", "قلعه و معماری کهن", "Castles and old architecture"),
        C("ruins", "ویرانه‌ها", "Ruins", "ancient ruins temple", "#D6D3D1", "ویرانه‌های تاریخی", "Historic ruins"),
        C("music", "موسیقی", "Music", "music concert piano guitar", "#F472B6", "ساز، صحنه و موسیقی", "Instruments, stages, and music"),
        C("fog", "مه", "Fog", "fog mist forest morning", "#CBD5E1", "مه صبح و منظره مه‌آلود", "Morning mist and foggy views"),
        C("meadow", "چمنزار", "Meadow", "meadow grass wildflowers", "#86EFAC", "چمنزار و گل‌های وحشی", "Meadows and wildflowers"),
        C("lion", "شیر", "Lion", "lion wildlife savanna", "#FBBF24", "شیر و حیات وحش", "Lions and wildlife"),
        C("wolf", "گرگ", "Wolf", "wolf wildlife forest", "#94A3B8", "گرگ در طبیعت", "Wolves in the wild"),
        C("horse", "اسب", "Horse", "horse meadow sunset", "#D6A36A", "اسب در دشت و غروب", "Horses in fields and sunset"),
        C("whale", "نهنگ", "Whale", "whale ocean underwater", "#38BDF8", "نهنگ و اقیانوس", "Whales and the ocean"),
        C("butterfly", "پروانه", "Butterfly", "butterfly flower macro", "#F9A8D4", "پروانه و نمای نزدیک", "Butterflies and close views"),
        C("macro", "ماکرو", "Macro", "macro nature detail", "#67E8F9", "جزئیات نزدیک طبیعت", "Close-up nature details"),
        C("interior", "فضای داخلی", "Interior", "interior design room", "#C4B5FD", "اتاق و طراحی داخلی", "Rooms and interior design"),
        C("market", "بازار", "Market", "market street bazaar", "#FB923C", "بازار و خیابان شلوغ", "Markets and busy streets"),
        C("canyon", "دره", "Canyon", "canyon rocks desert", "#F59E0B", "دره و صخره‌های بلند", "Canyons and tall rock walls"),
        C("island", "جزیره", "Island", "island tropical aerial", "#2DD4BF", "جزیره و نمای هوایی", "Islands and aerial views"),
        C("yacht", "قایق", "Yacht", "yacht boat sea", "#60A5FA", "قایق و دریانوردی", "Boats and sailing"),
        C("harbor", "بندر", "Harbor", "harbor port ships", "#64748B", "بندر و کشتی", "Harbors and ships"),
        C("bicycle", "دوچرخه", "Bicycle", "bicycle cycling road", "#4ADE80", "دوچرخه‌سواری و جاده", "Cycling and open roads"),
        C("ski", "اسکی", "Ski", "ski snow mountain", "#E0F2FE", "اسکی و کوه برفی", "Skiing and snowy peaks"),
        C("football", "فوتبال", "Football", "football soccer stadium", "#22C55E", "فوتبال و ورزشگاه", "Football and stadiums"),
        C("basketball", "بسکتبال", "Basketball", "basketball court arena", "#FB923C", "بسکتبال و سالن", "Basketball and arenas"),
        C("tennis", "تنیس", "Tennis", "tennis court match", "#A3E635", "تنیس و زمین مسابقه", "Tennis and match courts"),
        C("jungle", "جنگل بارانی", "Jungle", "jungle tropical rainforest", "#16A34A", "جنگل بارانی گرمسیری", "Tropical rainforest"),
        C("savanna", "ساوانا", "Savanna", "savanna africa sunset", "#F59E0B", "دشت آفریقا و غروب", "African plains and sunset"),
        C("storm", "طوفان", "Storm", "storm lightning sky", "#64748B", "طوفان، رعد و آسمان تاریک", "Storms, lightning, and dark skies"),
        C("stars", "ستاره‌ها", "Stars", "stars milky way night", "#A5B4FC", "آسمان پرستاره و راه شیری", "Starry skies and the Milky Way"),
        C("monochrome", "سیاه‌وسفید", "Monochrome", "black and white photography", "#E5E7EB", "عکاسی سیاه و سفید", "Black and white photography"),
        C("vintage", "قدیمی", "Vintage", "vintage retro film", "#D6A36A", "حال‌وهوای قدیمی و فیلم", "Vintage and retro film mood"),
        C("bamboo", "بامبو", "Bamboo", "bamboo forest path", "#4ADE80", "جنگل بامبو و مسیر سبز", "Bamboo forests and green paths"),
        C("lavender", "اسطوخودوس", "Lavender", "lavender field purple", "#C4B5FD", "مزرعه بنفش اسطوخودوس", "Purple lavender fields"),
        C("temple", "معبد", "Temple", "temple architecture sacred", "#F87171", "معبد و معماری مقدس", "Temples and sacred architecture"),
        C("neon", "نئون", "Neon", "neon lights sign night", "#E879F9", "نور نئون و شب شهری", "Neon lights and city nights"),
        C("mountainroad", "جاده کوهستانی", "Mountain Road", "mountain road winding", "#7AA2FF", "جاده پیچ‌درپیچ کوهستان", "Winding mountain roads"),
        C("campfire", "آتش کمپ", "Campfire", "campfire night forest", "#FB923C", "آتش شب و کمپینگ", "Night fires and camping"),
        C("snowmountain", "کوه برفی", "Snow Mountain", "snow mountain peak", "#BAE6FD", "قله برفی و سرمای کوه", "Snowy peaks and cold mountains"),
        C("tropical", "گرمسیری", "Tropical", "tropical palm beach", "#2DD4BF", "نخل، ساحل و رنگ گرمسیری", "Palms, shores, and tropical color"),
        C("cityscape", "افق شهر", "Cityscape", "cityscape skyline dusk", "#818CF8", "افق شهری در غروب", "City skylines at dusk"),
        C("librarynight", "کتاب شب", "Night Reading", "books candle night reading", "#D6D3D1", "کتاب، شمع و مطالعه شب", "Books, candles, and night reading"),
        C("drone", "هوایی", "Aerial", "aerial drone landscape", "#67E8F9", "نمای هوایی از زمین", "Aerial views of the land"),
        C("mushroom", "قارچ", "Mushroom", "mushroom forest macro", "#F472B6", "قارچ و کف جنگل", "Mushrooms and forest floors"),
        C("koi", "ماهی", "Koi", "koi fish pond", "#FB7185", "ماهی و برکه آرام", "Fish and calm ponds"),
        C("northernvillage", "روستا", "Village", "village countryside landscape", "#86EFAC", "روستا و حومه آرام", "Villages and quiet countryside"),
        C("skate", "اسکیت", "Skate", "skateboard street urban", "#F97316", "اسکیت و خیابان شهری", "Skateboarding and city streets"),
        C("swim", "شنا", "Swimming", "swimming pool water", "#38BDF8", "آب، استخر و شنا", "Water, pools, and swimming"),
        C("dual", "دو مانیتور", "Dual monitor", "ultrawide", "#7C6CFF", "عکس‌های عریض مناسب دو نمایشگر", "Ultrawide images for two displays", true),
        C("anime", "انیمیشنی", "Animated", "anime scenery", "#FB7185", "تصویرهای انیمیشنی و صحنه‌های انیمه", "Animated and anime-style scenes", true)
    ];

    public static IReadOnlyList<WallpaperCategory> Browseable { get; } =
        All.Where(c => !c.Hidden).ToList();

    public static WallpaperCategory? Find(string id) =>
        All.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase));

    private static WallpaperCategory C(string id, string fa, string en, string query, string accent, string desc, string descEn, bool hidden = false) =>
        new()
        {
            Id = id,
            TitleFa = fa,
            TitleEn = en,
            Query = query,
            Accent = accent,
            Description = desc,
            DescriptionEn = descEn,
            Hidden = hidden
        };
}
