using System;
using System.Collections.Generic;
using System.Linq;
using Fili.PlaySphere.Models;

namespace Fili.PlaySphere.DemoContent;

/// <summary>
/// Builds the in-memory sample universe: fictional consoles, games, collections,
/// achievements, saves and downloads with realistic relationships.
/// </summary>
public sealed class DemoContentSource : Fili.PlaySphere.Content.ILibraryContentSource
{
    public string Name => "FiliPlaySphere demo universe";

    public List<ConsolePlatform> CreateConsoles() => new()
    {
        new ConsolePlatform
        {
            Id = "nova", Name = "Nova Arcade", Manufacturer = "Stellar Amusements",
            Era = "1982 – 1990", Category = "Arcade",
            Description = "Coin-op cabinet hardware famous for its blistering sprite engine and six-button deck. The soundtrack chip alone made arcades hum for a decade.",
            ColorA = "#FF2E88", ColorB = "#5B1E5F", IconKey = "IconArcade",
            EmulatorCore = "novacab", CoreVersion = "3.4.1", ControllerProfile = "Arcade Stick",
        },
        new ConsolePlatform
        {
            Id = "pf8", Name = "PixelForge 8", Manufacturer = "Forge Electronics",
            Era = "1985 – 1992", Category = "8-bit home console",
            Description = "The 8-bit workhorse that brought arcade action to living rooms. Two square-wave channels, one triangle, and infinite charm.",
            ColorA = "#F65E3B", ColorB = "#7A1F3D", IconKey = "IconChip",
            EmulatorCore = "forge8", CoreVersion = "2.9.0", ControllerProfile = "Classic Pad",
        },
        new ConsolePlatform
        {
            Id = "hd16", Name = "HyperDrive 16", Manufacturer = "Kinetic Systems",
            Era = "1991 – 1997", Category = "16-bit home console",
            Description = "16-bit powerhouse renowned for parallax-heavy platformers and a legendary six-face-button controller.",
            ColorA = "#23D9E7", ColorB = "#1B2E7A", IconKey = "IconGamepad",
            EmulatorCore = "hyperion", CoreVersion = "5.1.2", ControllerProfile = "HyperPad 6",
            IsFavourite = true,
        },
        new ConsolePlatform
        {
            Id = "pstar", Name = "PocketStar", Manufacturer = "Forge Electronics",
            Era = "1994 – 2001", Category = "Handheld",
            Description = "A pocketable 4-shade wonder. Battery life measured in weeks, libraries measured in hundreds of cartridges.",
            ColorA = "#3DFF8A", ColorB = "#0E5A3A", IconKey = "IconHandheld",
            EmulatorCore = "starlet", CoreVersion = "1.8.4", ControllerProfile = "Compact Pad",
        },
        new ConsolePlatform
        {
            Id = "vx3d", Name = "Vertex 3D", Manufacturer = "Kinetic Systems",
            Era = "1996 – 2002", Category = "Early 3D console",
            Description = "The wobbly-polygon pioneer. Fog everywhere, draw distance optional, atmosphere unbeatable.",
            ColorA = "#8B5CF6", ColorB = "#2A1B5E", IconKey = "IconCube",
            EmulatorCore = "vertexgl", CoreVersion = "0.9.7-beta", ControllerProfile = "Tri-Grip",
        },
        new ConsolePlatform
        {
            Id = "orbit", Name = "OrbitDisc", Manufacturer = "Stellar Amusements",
            Era = "1998 – 2005", Category = "Disc-based console",
            Description = "CD-quality soundtracks, full-motion intros and hour-long RPGs across three discs. The couch cinema of its era.",
            ColorA = "#FFD447", ColorB = "#8A4A0E", IconKey = "IconDisc",
            EmulatorCore = "orbiter", CoreVersion = "4.2.0", ControllerProfile = "Orbit DualGrip",
            IsFavourite = true,
        },
    };

    public List<Game> CreateGames()
    {
        var now = DateTime.Now;
        var games = new List<Game>
        {
            // ---- Nova Arcade ----
            G("g01", "Neon Drift Racer", "nova", "Nova Arcade", 1987, "Stellar R&D", "Stellar Amusements",
              new[] { "Racing", "Arcade" },
              "Chain drifts through rain-slick neon streets to keep your combo meter alive. One credit, one crown.",
              38, "#FF2E88", "#2E1065", InstallState.Installed, fav: true, playtime: 1240, lastPlayedDays: 0.2,
              region: "World", format: ".nva", core: "novacab", compat: "Perfect", pad: "Arcade Stick"),
            G("g02", "Turbo Alley Brawl", "nova", "Nova Arcade", 1989, "Redline Works", "Stellar Amusements",
              new[] { "Beat 'em up", "Arcade" },
              "Four friends, one alley, endless waves of chrome goons. The co-op brawler that ate a generation's pocket money.",
              41, "#F97316", "#7C2D12", InstallState.Installed, playtime: 645, lastPlayedDays: 3,
              region: "World", format: ".nva", core: "novacab", compat: "Perfect", pad: "Arcade Stick"),
            G("g03", "Galaxy Vanguard", "nova", "Nova Arcade", 1984, "Stellar R&D", "Stellar Amusements",
              new[] { "Shoot 'em up", "Arcade" },
              "Vertical-scrolling bullet ballet. Defend the colony ships and learn every attack wave by heart.",
              22, "#22D3EE", "#0E7490", InstallState.NotInstalled,
              region: "World", format: ".nva", core: "novacab", compat: "Great", pad: "Arcade Stick"),

            // ---- PixelForge 8 ----
            G("g04", "Castle of Echoes", "pf8", "PixelForge 8", 1988, "Moonlit Pixel", "Forge Electronics",
              new[] { "Action", "Adventure" },
              "Explore a cursed castle where every room repeats a whispered clue. Map it, master it, break the echo.",
              4, "#8B5CF6", "#312E81", InstallState.Installed, fav: true, playtime: 980, lastPlayedDays: 1, rating: 5,
              region: "World", format: ".pf8", core: "forge8", compat: "Perfect", pad: "Classic Pad"),
            G("g05", "Mega Blaster II", "pf8", "PixelForge 8", 1990, "Redline Works", "Forge Electronics",
              new[] { "Platformer", "Action" },
              "Run-and-gun perfection with weapon-stealing boss fights. The sequel that defined tight controls.",
              3, "#38BDF8", "#1E3A8A", InstallState.Installed, playtime: 300, lastPlayedDays: 9, rating: 4,
              region: "World", format: ".pf8", core: "forge8", compat: "Perfect", pad: "Classic Pad"),
            G("g06", "Puzzle Bots", "pf8", "PixelForge 8", 1991, "Tinker Tape", "Forge Electronics",
              new[] { "Puzzle" },
              "Route little robots through conveyor mazes before the factory whistle blows. Deceptively adorable, brutally clever.",
              2, "#34D399", "#065F46", InstallState.NotInstalled,
              region: "World", format: ".pf8", core: "forge8", compat: "Perfect", pad: "Classic Pad"),
            G("g07", "Bit Quest", "pf8", "PixelForge 8", 1987, "Moonlit Pixel", "Forge Electronics",
              new[] { "RPG", "Adventure" },
              "The 8-bit RPG that fit an overworld, four dungeons and a dragon into 256 kilobits.",
              3, "#FBBF24", "#92400E", InstallState.NotInstalled, fav: true,
              region: "World", format: ".pf8", core: "forge8", compat: "Great", pad: "Classic Pad"),

            // ---- HyperDrive 16 ----
            G("g08", "Shadow of the Serpent", "hd16", "HyperDrive 16", 1993, "Obsidian Forge", "Kinetic Systems",
              new[] { "Action", "Adventure" },
              "A silent swordsman crosses a poisoned empire. Moody parallax jungles and one of the great 16-bit soundtracks.",
              12, "#10B981", "#064E3B", InstallState.Installed, fav: true, playtime: 1820, lastPlayedDays: 0.5, rating: 5,
              region: "World", format: ".hd", core: "hyperion", compat: "Perfect", pad: "HyperPad 6"),
            G("g09", "Sky Pirates of Aria", "hd16", "HyperDrive 16", 1994, "Cloudworks", "Kinetic Systems",
              new[] { "Platformer", "Adventure" },
              "Swashbuckling platformer aboard drifting sky galleons. Swing, glide and duel across seven wind kingdoms.",
              14, "#60A5FA", "#1E40AF", InstallState.Downloading, playtime: 0,
              region: "World", format: ".hd", core: "hyperion", compat: "Perfect", pad: "HyperPad 6"),
            G("g10", "Hyper Volley", "hd16", "HyperDrive 16", 1992, "Redline Works", "Kinetic Systems",
              new[] { "Sports", "Multiplayer" },
              "Four-player beach volleyball with super-spikes that scorch the sand. The party cartridge.",
              9, "#F472B6", "#9D174D", InstallState.Installed, playtime: 410, lastPlayedDays: 6,
              region: "World", format: ".hd", core: "hyperion", compat: "Perfect", pad: "HyperPad 6"),
            G("g11", "Chrono Circuit", "hd16", "HyperDrive 16", 1995, "Obsidian Forge", "Kinetic Systems",
              new[] { "Racing", "Sci-fi" },
              "Anti-gravity racing across time-looped tracks; your ghost from the last lap is also your rival.",
              16, "#A78BFA", "#4C1D95", InstallState.NotInstalled,
              region: "World", format: ".hd", core: "hyperion", compat: "Great", pad: "HyperPad 6"),
            G("g12", "Forest of Whispers", "hd16", "HyperDrive 16", 1996, "Moonlit Pixel", "Kinetic Systems",
              new[] { "RPG" },
              "A late-era RPG masterpiece where the forest remembers every promise you break.",
              24, "#4ADE80", "#14532D", InstallState.Queued,
              region: "World", format: ".hd", core: "hyperion", compat: "Perfect", pad: "HyperPad 6"),

            // ---- PocketStar ----
            G("g13", "Pocket Peril", "pstar", "PocketStar", 1996, "Tinker Tape", "Forge Electronics",
              new[] { "Platformer" },
              "Bite-sized platforming built for bus rides. 60 stages, one screen each, zero filler.",
              1, "#86EFAC", "#166534", InstallState.Installed, playtime: 230, lastPlayedDays: 12,
              region: "World", format: ".pkt", core: "starlet", compat: "Perfect", pad: "Compact Pad"),
            G("g14", "Star Courier", "pstar", "PocketStar", 1997, "Cloudworks", "Forge Electronics",
              new[] { "Adventure", "Sci-fi" },
              "Deliver packages across a pocket-sized galaxy. Part trading sim, part gentle space opera.",
              2, "#93C5FD", "#1E3A8A", InstallState.Installed, fav: true, playtime: 540, lastPlayedDays: 2, rating: 4,
              region: "World", format: ".pkt", core: "starlet", compat: "Perfect", pad: "Compact Pad"),
            G("g15", "Dungeon Delvers", "pstar", "PocketStar", 1999, "Obsidian Forge", "Forge Electronics",
              new[] { "RPG", "Roguelike" },
              "Descend, die, learn, repeat. The handheld roguelike with the famous 'one more floor' curse.",
              2, "#FCA5A5", "#7F1D1D", InstallState.NotInstalled,
              region: "World", format: ".pkt", core: "starlet", compat: "Great", pad: "Compact Pad"),

            // ---- Vertex 3D ----
            G("g16", "Robo Rumble Arena", "vx3d", "Vertex 3D", 1997, "Redline Works", "Kinetic Systems",
              new[] { "Fighting", "Multiplayer" },
              "Customisable junkyard robots trade haymakers in low-poly arenas. Losing an arm is a strategy.",
              320, "#FB923C", "#7C2D12", InstallState.Installed, playtime: 150, lastPlayedDays: 20,
              region: "World", format: ".vx", core: "vertexgl", compat: "Playable", pad: "Tri-Grip"),
            G("g17", "Midnight Rally", "vx3d", "Vertex 3D", 1998, "Stellar R&D", "Kinetic Systems",
              new[] { "Racing" },
              "Headlights, fog and gravel. The night-stage rally sim that made analogue triggers essential.",
              410, "#818CF8", "#312E81", InstallState.Failed,
              region: "World", format: ".vx", core: "vertexgl", compat: "Playable", pad: "Tri-Grip"),
            G("g18", "Iron Phantom", "vx3d", "Vertex 3D", 1999, "Obsidian Forge", "Kinetic Systems",
              new[] { "Stealth", "Action" },
              "Slip past patrols as a decommissioned war machine that refuses to be scrapped. Fog is your friend.",
              380, "#94A3B8", "#1E293B", InstallState.NotInstalled, fav: true,
              region: "World", format: ".vx", core: "vertexgl", compat: "Great", pad: "Tri-Grip"),

            // ---- OrbitDisc ----
            G("g19", "The Last Signal", "orbit", "OrbitDisc", 2000, "Cloudworks", "Stellar Amusements",
              new[] { "Adventure", "Sci-fi" },
              "A lighthouse keeper on a drowned Earth answers a radio signal that shouldn't exist. Three discs of slow-burn wonder.",
              1450, "#67E8F9", "#155E75", InstallState.Installed, fav: true, playtime: 2210, lastPlayedDays: 0.1, rating: 5,
              region: "World", format: ".odi", core: "orbiter", compat: "Perfect", pad: "Orbit DualGrip"),
            G("g20", "Galactic Farmer", "orbit", "OrbitDisc", 2001, "Tinker Tape", "Stellar Amusements",
              new[] { "Simulation" },
              "Terraform asteroid paddocks, breed star-sheep, and sell moon-wool at the orbital market.",
              900, "#BEF264", "#3F6212", InstallState.Paused,
              region: "World", format: ".odi", core: "orbiter", compat: "Perfect", pad: "Orbit DualGrip"),
            G("g21", "Crystal Caverns", "orbit", "OrbitDisc", 1999, "Moonlit Pixel", "Stellar Amusements",
              new[] { "Puzzle", "Adventure" },
              "Refract light beams through living crystal to wake a sleeping cave civilisation.",
              700, "#E879F9", "#701A75", InstallState.NotInstalled,
              region: "World", format: ".odi", core: "orbiter", compat: "Great", pad: "Orbit DualGrip"),
            G("g22", "Cosmo Kart Grand Prix", "orbit", "OrbitDisc", 2002, "Stellar R&D", "Stellar Amusements",
              new[] { "Racing", "Multiplayer" },
              "Karts, comets and unforgivable item luck. The four-player friendship-ender.",
              1100, "#FDE047", "#854D0E", InstallState.Installed, playtime: 860, lastPlayedDays: 4, rating: 4,
              region: "World", format: ".odi", core: "orbiter", compat: "Perfect", pad: "Orbit DualGrip"),
        };

        return games;
    }

    private static Game G(
        string id, string title, string consoleId, string consoleName, int year,
        string dev, string pub, string[] genres, string desc, double sizeMb,
        string colorA, string colorB, InstallState state,
        bool fav = false, int playtime = 0, double lastPlayedDays = -1, int rating = 0,
        string region = "World", string format = ".fsr", string core = "filisphere-core",
        string compat = "Perfect", string pad = "Standard Pad")
    {
        var idNum = int.Parse(id[1..]);
        var game = new Game
        {
            Id = id, Title = title, ConsoleId = consoleId, ConsoleName = consoleName,
            ReleaseYear = year, Developer = dev, Publisher = pub, Genres = genres,
            Description = desc, SizeMb = sizeMb, ColorA = colorA, ColorB = colorB,
            AddedDate = DateTime.Now.AddDays(-(idNum * 5 % 90) - 1),
            Region = region, FileFormat = format, EmulatorCore = core,
            Compatibility = compat, ControllerProfile = pad,
            InstallState = state,
            IsFavourite = fav,
            PlaytimeMinutes = playtime,
            Rating = rating,
        };
        if (lastPlayedDays >= 0)
            game.LastPlayed = DateTime.Now.AddDays(-lastPlayedDays);
        if (state == InstallState.Downloading)
            game.DownloadProgress = 42;
        return game;
    }

    public List<GameCollection> CreateCollections(List<Game> games)
    {
        GameCollection C(string id, string name, string desc, bool builtIn, double updatedDaysAgo, params string[] ids)
        {
            var c = new GameCollection
            {
                Id = id, IsBuiltIn = builtIn,
                Name = name, Description = desc,
                LastUpdated = DateTime.Now.AddDays(-updatedDaysAgo)
            };
            foreach (var g in ids) c.GameIds.Add(g);
            return c;
        }

        var favourites = games.Where(g => g.IsFavourite).Select(g => g.Id).ToArray();
        var recent = games.Where(g => g.LastPlayed != null)
                          .OrderByDescending(g => g.LastPlayed)
                          .Take(8).Select(g => g.Id).ToArray();

        return new List<GameCollection>
        {
            C("c-fav", "Favourites", "Everything you have marked with a heart.", true, 0.3, favourites),
            C("c-recent", "Recently Played", "Automatically tracks your latest sessions.", true, 0.1, recent),
            C("c-done", "Completed", "Credits rolled, spirits lifted.", false, 12, "g04", "g08", "g05"),
            C("c-multi", "Multiplayer Night", "Grab three controllers and order pizza.", false, 4, "g10", "g16", "g22", "g02"),
            C("c-child", "Childhood Classics", "The carpet-burn era, preserved.", false, 40, "g01", "g04", "g05", "g07", "g13"),
            C("c-backlog", "Backlog", "One day. Definitely. Probably.", false, 2, "g12", "g15", "g18", "g21", "g11", "g06"),
        };
    }

    public List<Achievement> CreateAchievements()
    {
        Achievement A(string id, string gameId, string title, string desc, double rarity,
            bool unlocked, double unlockedDaysAgo = 0, bool hidden = false,
            int target = 0, int current = 0)
        {
            var a = new Achievement
            {
                Id = id, GameId = gameId, Title = title, Description = desc,
                RarityPercent = rarity, IsHidden = hidden, ProgressTarget = target,
                IsUnlocked = unlocked,
                ProgressCurrent = current,
            };
            if (unlocked)
                a.UnlockedDate = DateTime.Now.AddDays(-unlockedDaysAgo);
            return a;
        }

        return new List<Achievement>
        {
            // Neon Drift Racer
            A("a01", "g01", "First Ignition", "Finish your first race.", 92, true, 300),
            A("a02", "g01", "Chain Lightning", "Hold a drift combo for 30 seconds.", 18, true, 12),
            A("a03", "g01", "Ghost of the Grid", "Beat the developer ghost on Neon Circuit.", 2.1, false),
            A("a04", "g01", "Rain Dancer", "Win 50 races in rain conditions.", 9, false, target: 50, current: 34),
            // Castle of Echoes
            A("a05", "g04", "First Whisper", "Hear your first echo clue.", 88, true, 200),
            A("a06", "g04", "Cartographer", "Reveal the entire castle map.", 24, true, 40),
            A("a07", "g04", "Break the Echo", "Complete the game.", 31, true, 35),
            A("a08", "g04", "Silent Run", "Complete the castle without triggering a single echo.", 1.4, false, hidden: true),
            // Shadow of the Serpent
            A("a09", "g08", "Venom Immunity", "Survive the poison marsh without an antidote.", 12, true, 3),
            A("a10", "g08", "Serpent Slayer", "Defeat the Grand Serpent.", 28, true, 1),
            A("a11", "g08", "Blade Untouched", "Finish any chapter without taking damage.", 4.5, false),
            A("a12", "g08", "Collector of Scales", "Find all 40 hidden scales.", 7, false, target: 40, current: 26),
            // The Last Signal
            A("a13", "g19", "Hello?", "Answer the signal.", 95, true, 60),
            A("a14", "g19", "Keeper of the Light", "Restore all six beacons.", 33, true, 5, target: 6, current: 6),
            A("a15", "g19", "What the Sea Kept", "Discover the truth beneath the lighthouse.", 11, false, hidden: true),
            // Cosmo Kart
            A("a16", "g22", "Podium Debut", "Finish a cup in the top three.", 76, true, 90),
            A("a17", "g22", "Comet Dodger", "Win a race without being hit by a single item.", 6, true, 0.5),
            A("a18", "g22", "Full Constellation", "Gold every cup on hard.", 3.2, false),
            // Star Courier
            A("a19", "g14", "First Delivery", "Complete your first contract.", 90, true, 100),
            A("a20", "g14", "Round Trip", "Visit every station in one journey.", 8, false),
            // Mega Blaster II
            A("a21", "g05", "Arsenal", "Collect every boss weapon.", 21, true, 70),
            A("a22", "g05", "Buster Only", "Beat the game using the starter blaster.", 2.8, false),
            // Hyper Volley
            A("a23", "g10", "Beach Party", "Play a four-player match.", 44, true, 15),
            A("a24", "g10", "Scorcher", "Land 100 super-spikes.", 13, false, target: 100, current: 71),
            // Turbo Alley Brawl
            A("a25", "g02", "Alley Cat", "Clear stage one.", 85, true, 250),
            A("a26", "g02", "One Credit Clear", "Finish the game on a single credit.", 1.1, false),
            // Pocket Peril
            A("a27", "g13", "Commuter", "Clear 10 stages.", 66, true, 55),
            A("a28", "g13", "Speedrunner", "Clear any stage in under 20 seconds.", 15, true, 30),
        };
    }

    public List<SaveFile> CreateSaves()
    {
        SaveFile S(string id, string gameId, string label, SaveKind kind, double sizeKb,
            double modifiedDaysAgo, SaveSyncState sync, int slot = 0)
        {
            return new SaveFile
            {
                Id = id, GameId = gameId, Label = label, Kind = kind,
                SizeKb = sizeKb, Slot = slot,
                Modified = DateTime.Now.AddDays(-modifiedDaysAgo),
                SyncState = sync,
            };
        }

        return new List<SaveFile>
        {
            S("s01", "g19", "Chapter 7 — The Drowned Archive", SaveKind.Manual, 256, 0.1, SaveSyncState.Synced),
            S("s02", "g19", "Autosave", SaveKind.Auto, 256, 0.05, SaveSyncState.Syncing),
            S("s03", "g19", "Before the storm", SaveKind.SaveState, 4200, 1.2, SaveSyncState.LocalOnly, slot: 1),
            S("s04", "g08", "Poison Marsh camp", SaveKind.Manual, 96, 0.6, SaveSyncState.Conflict),
            S("s05", "g08", "Autosave", SaveKind.Auto, 96, 0.5, SaveSyncState.Synced),
            S("s06", "g04", "Throne room key found", SaveKind.SaveState, 1800, 1, SaveSyncState.Synced, slot: 2),
            S("s07", "g14", "Deep space route", SaveKind.Manual, 48, 2, SaveSyncState.LocalOnly),
            S("s08", "g22", "150cc unlocked", SaveKind.Manual, 64, 4, SaveSyncState.Synced),
            S("s09", "g13", "Autosave", SaveKind.Auto, 32, 12, SaveSyncState.LocalOnly),
        };
    }

    /// <summary>Downloads in mixed states; the active one is animated by the download service.</summary>
    public List<DownloadTask> CreateDownloads(IReadOnlyList<Game> games)
    {
        Game Find(string id) => games.First(g => g.Id == id);

        var active = new DownloadTask { Id = "d1", Game = Find("g09"), State = DownloadState.Active };
        active.DownloadedMb = active.TotalMb * 0.42;
        active.SpeedMbps = 1.6;

        var queued = new DownloadTask { Id = "d2", Game = Find("g12"), State = DownloadState.Queued };

        var paused = new DownloadTask { Id = "d3", Game = Find("g20"), State = DownloadState.Paused };
        paused.DownloadedMb = paused.TotalMb * 0.67;

        var done = new DownloadTask { Id = "d4", Game = Find("g22"), State = DownloadState.Completed };
        done.DownloadedMb = done.TotalMb;

        var failed = new DownloadTask
        {
            Id = "d5", Game = Find("g17"), State = DownloadState.Failed,
            Error = "Checksum mismatch — the source file appears corrupted."
        };
        failed.DownloadedMb = failed.TotalMb * 0.18;

        return new List<DownloadTask> { active, queued, paused, done, failed };
    }

    public Dictionary<string, string> CreateStoreAccounts() => new()
    {
        ["steam"] = "player_one",
        ["gog"] = "PlayerOne_84",
    };

    public List<StoreGame> CreateStoreGames()
    {
        StoreGame S(string id, string title, string storeId, string storeName, int year,
            string dev, string[] genres, string desc, double sizeMb, string colorA, string colorB,
            InstallState state = InstallState.NotInstalled, bool fav = false,
            int playtime = 0, double lastPlayedDays = -1)
        {
            var game = new StoreGame
            {
                Id = id, Title = title, StoreId = storeId, StoreName = storeName,
                ReleaseYear = year, Developer = dev, Genres = genres, Description = desc,
                SizeMb = sizeMb, ColorA = colorA, ColorB = colorB,
                InstallState = state, IsFavourite = fav, PlaytimeMinutes = playtime,
            };
            if (lastPlayedDays >= 0)
                game.LastPlayed = DateTime.Now.AddDays(-lastPlayedDays);
            return game;
        }

        return new List<StoreGame>
        {
            // ---- Steam ----
            S("sg01", "Voidbreaker", "steam", "Steam", 2021, "Ionflux Studio",
              new[] { "Action", "Roguelike" },
              "Carve escape routes through a collapsing megastructure with a gravity-severing blade.",
              4200, "#66C0F4", "#1B2838", InstallState.Installed, fav: true, playtime: 3480, lastPlayedDays: 0.3),
            S("sg02", "Harvest Under Neon", "steam", "Steam", 2022, "Softglow Games",
              new[] { "Simulation", "RPG" },
              "Run a rooftop farm above a cyberpunk arcology. Every customer has a story and a favourite pepper.",
              1800, "#3DFF8A", "#123B2A", InstallState.Installed, playtime: 5210, lastPlayedDays: 1),
            S("sg03", "Tactics of the Tide", "steam", "Steam", 2019, "Saltmarsh Interactive",
              new[] { "Strategy" },
              "Naval grid tactics where the tide table is the real boss.",
              2600, "#4E9BFF", "#122B4E", playtime: 640, lastPlayedDays: 44),
            S("sg04", "Depths of Ferrum", "steam", "Steam", 2023, "Ionflux Studio",
              new[] { "Metroidvania" },
              "Descend a rusting world-machine and rewire it from the inside.",
              3100, "#FB923C", "#4A1D08", InstallState.Downloading),
            S("sg05", "Cartridge Tycoon", "steam", "Steam", 2020, "Softglow Games",
              new[] { "Simulation", "Management" },
              "Build a fictional 80s game company from garage to gigafab.",
              950, "#FFD447", "#5A4008", fav: true),

            // ---- Epic Games Store ----
            S("sg06", "Skyline Zero", "epic", "Epic Games Store", 2022, "Vector North",
              new[] { "Racing", "Open world" },
              "Anti-grav street racing across a city that rebuilds itself every dawn.",
              5200, "#9D6BFF", "#241040"),
            S("sg07", "The Gilded Hollow", "epic", "Epic Games Store", 2021, "Lanternworks",
              new[] { "Adventure", "Puzzle" },
              "A clockwork town froze mid-second; you are the only thing still ticking.",
              2900, "#FFD447", "#3B2A08"),
            S("sg08", "Redline Requiem", "epic", "Epic Games Store", 2023, "Vector North",
              new[] { "Shooter" },
              "A synthwave boomer-shooter about outrunning your own high score.",
              3800, "#FF2E88", "#3B0A22"),

            // ---- GOG ----
            S("sg09", "Chronicles of Emberfall", "gog", "GOG.com", 2018, "Quillheart",
              new[] { "RPG" },
              "A DRM-free epic about a kingdom that banned fire and the librarian who hid one.",
              2100, "#F65E3B", "#4A1408", InstallState.Installed, fav: true, playtime: 7420, lastPlayedDays: 2),
            S("sg10", "Blacksail Bay", "gog", "GOG.com", 2016, "Saltmarsh Interactive",
              new[] { "Adventure", "Point & click" },
              "A pirate-noir mystery told across one storm-locked harbour town.",
              1400, "#23D9E7", "#0A2E38", InstallState.Installed, playtime: 1310, lastPlayedDays: 9),
            S("sg11", "Runes & Ruins Remastered", "gog", "GOG.com", 2015, "Quillheart",
              new[] { "RPG", "Classic" },
              "The 1998 dungeon classic, remastered with its famously unfair secret floor intact.",
              780, "#86328A", "#2B1030"),
            S("sg12", "Papercut Kingdoms", "gog", "GOG.com", 2020, "Lanternworks",
              new[] { "Strategy", "Puzzle" },
              "Fold armies out of living origami in a kingdom made of stationery.",
              650, "#3DFF8A", "#0E4A2E"),

            // ---- Amazon Games ----
            S("sg13", "Driftlands Prime", "amazon", "Amazon Games", 2022, "Kiln & Karve",
              new[] { "Survival", "Crafting" },
              "Terraform drifting sky-islands and ship your goods by zeppelin.",
              4700, "#FF9900", "#3A2405"),
            S("sg14", "Neon Abyss Anglers", "amazon", "Amazon Games", 2021, "Softglow Games",
              new[] { "Fishing", "Horror" },
              "Deep-sea fishing where the fish glow — and remember you.",
              1200, "#23D9E7", "#082838"),
            S("sg15", "Fort Ninefold", "amazon", "Amazon Games", 2019, "Kiln & Karve",
              new[] { "Tower defence" },
              "Nine walls, nine sieges, one increasingly nervous garrison.",
              900, "#FF5470", "#3B0A14"),
        };
    }

    public List<AppNotification> CreateNotifications() => new()
    {
        new AppNotification
        {
            Title = "Download complete",
            Message = "Cosmo Kart Grand Prix is ready to play.",
            IconKey = "IconDownload", Timestamp = DateTime.Now.AddMinutes(-18)
        },
        new AppNotification
        {
            Title = "Achievement unlocked",
            Message = "Comet Dodger — win a race without being hit.",
            IconKey = "IconTrophy", Timestamp = DateTime.Now.AddHours(-3)
        },
        new AppNotification
        {
            Title = "Save conflict",
            Message = "Shadow of the Serpent has a cloud sync conflict.",
            IconKey = "IconWarning", Timestamp = DateTime.Now.AddHours(-7)
        },
        new AppNotification
        {
            Title = "Core update available",
            Message = "vertexgl 0.9.8 improves Midnight Rally compatibility.",
            IconKey = "IconChip", Timestamp = DateTime.Now.AddDays(-1)
        },
    };
}
