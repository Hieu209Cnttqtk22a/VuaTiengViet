# 🚀 VuaTiengViet - Future Development Roadmap

## Executive Summary

This document outlines the comprehensive future development plan for **VuaTiengViet**, a Vietnamese language trivia game built on WPF .NET 8.0. The roadmap incorporates the current feature ideas and extends them with strategic enhancements to improve player engagement, monetization potential, and overall user experience.

**Current Project Status:**
- ✅ Complete authentication system (login/register/password recovery)
- ✅ Multi-round gameplay (Vong1, Vong2, Vong3) with 3 difficulty levels
- ✅ Leaderboard system (all-time rankings)
- ✅ Coin-based economy (tips/hints system)
- ✅ SQLite database with migration support
- ✅ Admin panel for content management
- ✅ Material Design UI with animations

---

## 📊 Priority Matrix

| Feature | Priority | Effort | Impact | Timeline |
|---------|----------|--------|--------|----------|
| Achievement System | **HIGH** | Medium | High | Q1 2025 |
| First-Time Tutorial | **HIGH** | Low | High | Q1 2025 |
| Weekly/Monthly Leaderboards | **HIGH** | Medium | High | Q1 2025 |
| Shop Store | **MEDIUM** | High | High | Q2 2025 |
| Seasonal Cosmetics | **MEDIUM** | Medium | Medium | Q2 2025 |
| Daily Quests | **MEDIUM** | Medium | High | Q2 2025 |
| Social Features | **LOW** | High | Medium | Q3 2025 |
| Power-Up System | **LOW** | Medium | Medium | Q3 2025 |

---

## 🎯 Phase 1: Core Engagement Features (Q1 2025)

### 1.1 Achievement System ⭐

**Objective:** Increase player retention through milestone-based rewards and progression tracking.

#### Database Schema Extensions
```sql
-- New table for achievement definitions
CREATE TABLE Achievements (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    AchievementKey TEXT UNIQUE NOT NULL,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    Icon TEXT,                          -- Asset path
    Category TEXT NOT NULL,             -- 'gameplay', 'mastery', 'collector', 'social'
    Tier TEXT NOT NULL,                 -- 'bronze', 'silver', 'gold', 'platinum'
    RequirementType TEXT NOT NULL,      -- 'score', 'games_played', 'streak', 'perfect_round'
    RequirementValue INTEGER NOT NULL,
    RewardCoins INTEGER DEFAULT 0,
    IsSecret INTEGER DEFAULT 0,         -- Hidden achievements
    CreatedUtc TEXT NOT NULL
);

-- Player achievement progress tracking
CREATE TABLE PlayerAchievements (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PlayerEmail TEXT NOT NULL,
    AchievementKey TEXT NOT NULL,
    Progress INTEGER DEFAULT 0,
    IsCompleted INTEGER DEFAULT 0,
    CompletedUtc TEXT,
    FOREIGN KEY (PlayerEmail) REFERENCES PlayerData(Email),
    FOREIGN KEY (AchievementKey) REFERENCES Achievements(AchievementKey),
    UNIQUE(PlayerEmail, AchievementKey)
);
```

#### Achievement Categories

**Gameplay Achievements:**
- 🎮 First Steps: Complete your first game
- 🏃 Quick Learner: Complete 10 games
- 📚 Knowledge Seeker: Complete 50 games
- 🧠 Vietnamese Master: Complete 200 games
- ⚡ Speed Demon: Answer 10 questions in under 5 seconds each
- 🎯 Perfectionist: Get 100% accuracy in a game

**Mastery Achievements:**
- 🥉 Bronze Scholar: Reach 500 total points
- 🥈 Silver Linguist: Reach 2,000 total points
- 🥇 Gold Wordsmith: Reach 5,000 total points
- 💎 Platinum Sage: Reach 10,000 total points
- 🔥 Win Streak: Win 5 games in a row
- 🌟 Difficulty Master: Complete all difficulty levels

**Collector Achievements:**
- 💰 Coin Collector: Earn 1,000 coins
- 🏆 Trophy Hunter: Unlock 10 achievements
- 🎨 Fashionista: Own 5 cosmetic items (future feature)

#### Implementation Details

**C# Model:**
```csharp
// DomainModels/Achievement.cs
namespace VuaTiengViet.DomainModels
{
    public class Achievement
    {
        public int Id { get; set; }
        public string AchievementKey { get; set; } = "";
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string Icon { get; set; } = "";
        public AchievementCategory Category { get; set; }
        public AchievementTier Tier { get; set; }
        public RequirementType RequirementType { get; set; }
        public int RequirementValue { get; set; }
        public int RewardCoins { get; set; }
        public bool IsSecret { get; set; }
        public DateTime CreatedUtc { get; set; }
    }
    
    public class PlayerAchievement
    {
        public int Id { get; set; }
        public string PlayerEmail { get; set; } = "";
        public string AchievementKey { get; set; } = "";
        public int Progress { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedUtc { get; set; }
    }
    
    public enum AchievementCategory
    {
        Gameplay,
        Mastery,
        Collector,
        Social
    }
    
    public enum AchievementTier
    {
        Bronze,
        Silver,
        Gold,
        Platinum
    }
    
    public enum RequirementType
    {
        Score,
        GamesPlayed,
        WinStreak,
        PerfectRound,
        CoinsEarned,
        AchievementsUnlocked,
        CosmeticsOwned
    }
}
```

**Service Layer:**
```csharp
// Services/AchievementService.cs
namespace VuaTiengViet.Services
{
    public class AchievementService
    {
        private readonly string _dbPath;
        
        public void CheckAndUpdateAchievements(PlayerData player, GameResult result)
        {
            // Automatically check achievements after each game
            var achievements = GetPlayerAchievements(player.Email);
            
            foreach (var achievement in GetAllAchievements())
            {
                if (IsAchievementCompleted(player, achievement, result))
                {
                    UnlockAchievement(player.Email, achievement.AchievementKey);
                    ShowAchievementPopup(achievement);
                    RewardPlayer(player, achievement.RewardCoins);
                }
            }
        }
        
        public List<Achievement> GetAllAchievements();
        public List<PlayerAchievement> GetPlayerAchievements(string email);
        public void UnlockAchievement(string email, string achievementKey);
        public double GetCompletionPercentage(string email);
    }
}
```

**UI Components:**
- **Achievements Panel:** New window/tab in UserMenu showing all achievements
- **Progress Bars:** Visual representation of progress toward each achievement
- **Unlock Popup:** Animated notification when achievement is unlocked
- **Badge Display:** Show earned badges on player profile

**UI/UX Considerations:**
- Toast notification system for achievement unlocks
- Sound effects for unlock moments
- Profile badge showcase (top 3 achievements)
- Achievement wall/gallery view
- Filter by category/completion status

---

### 1.2 First-Time Tutorial System 📚

**Objective:** Reduce user drop-off by providing clear onboarding for new players.

#### Implementation Strategy

**Database Flag:**
```sql
ALTER TABLE PlayerData ADD COLUMN HasCompletedTutorial INTEGER DEFAULT 0;
```

**Tutorial Flow:**

1. **Welcome Screen** (Step 1/5)
   - Welcome message
   - Brief game introduction
   - "Let's get started!" CTA

2. **Game Modes Overview** (Step 2/5)
   - Vong1: Multiple choice questions
   - Vong2: True/False rapid fire
   - Vong3: Time attack mode
   - Visual previews of each mode

3. **Difficulty Levels** (Step 3/5)
   - Easy: 🟢 Beginner-friendly
   - Normal: 🟡 Moderate challenge
   - Hard: 🔴 Expert level
   - Recommendation: Start with Easy

4. **Coins & Tips System** (Step 4/5)
   - How to earn coins
   - Using hints/tips during gameplay
   - Cost breakdown

5. **Interactive Demo** (Step 5/5)
   - Play 3 sample questions
   - Test hint system
   - Immediate feedback
   - Completion reward: 100 bonus coins

**C# Implementation:**
```csharp
// ViewModels/TutorialViewModel.cs
namespace VuaTiengViet.ViewModels
{
    public class TutorialViewModel : INotifyPropertyChanged
    {
        private int _currentStep = 1;
        private const int TotalSteps = 5;
        
        public int CurrentStep 
        { 
            get => _currentStep; 
            set 
            { 
                _currentStep = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(ProgressPercentage));
            } 
        }
        
        public double ProgressPercentage => (CurrentStep / (double)TotalSteps) * 100;
        
        public ICommand NextStepCommand { get; }
        public ICommand PreviousStepCommand { get; }
        public ICommand SkipTutorialCommand { get; }
        public ICommand CompleteTutorialCommand { get; }
        
        private void CompleteTutorial()
        {
            // Mark tutorial as completed
            _player.HasCompletedTutorial = true;
            _player.Coins += 100; // Welcome bonus
            _playerStore.Upsert(_player);
            
            // Show completion message
            ShowSuccessMessage("Tutorial completed! You earned 100 coins!");
        }
    }
}
```

**XAML Views:**
- `Views/TutorialWindow.xaml` - Main tutorial container
- Step-by-step content panels
- Progress indicator
- Skip button (for experienced users)
- Material Design transitions between steps

**Trigger Conditions:**
- Show on first login after registration
- Accessible from Help menu anytime
- Can be reset by player in settings

---

### 1.3 Time-Based Leaderboards ⏰

**Objective:** Increase competitive engagement with rotating leaderboard periods.

#### Database Schema
```sql
-- Extend existing leaderboard with time periods
CREATE TABLE LeaderboardEntries (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PlayerEmail TEXT NOT NULL,
    Score INTEGER NOT NULL,
    Difficulty TEXT NOT NULL,          -- 'Easy', 'Normal', 'Hard'
    Period TEXT NOT NULL,               -- 'all_time', 'weekly', 'monthly'
    WeekNumber INTEGER,                 -- ISO week number
    MonthNumber INTEGER,                -- 1-12
    Year INTEGER NOT NULL,
    RecordedUtc TEXT NOT NULL,
    FOREIGN KEY (PlayerEmail) REFERENCES PlayerData(Email)
);

-- Leaderboard rewards tracking
CREATE TABLE LeaderboardRewards (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PlayerEmail TEXT NOT NULL,
    Period TEXT NOT NULL,
    Rank INTEGER NOT NULL,
    RewardCoins INTEGER NOT NULL,
    ClaimedUtc TEXT NOT NULL,
    FOREIGN KEY (PlayerEmail) REFERENCES PlayerData(Email)
);
```

#### Leaderboard Types

**All-Time Leaderboard** (Existing - Enhanced)
- Top 100 players ever
- No reset
- Filter by difficulty level
- Badge for top 10

**Weekly Leaderboard** (New)
- Resets every Monday 00:00 UTC
- Top 50 players
- Prizes:
  - 1st: 500 coins + 🥇 Weekly Champion badge
  - 2nd: 300 coins + 🥈 Silver Medalist badge
  - 3rd: 200 coins + 🥉 Bronze Medalist badge
  - Top 10: 100 coins
  - Top 50: 50 coins

**Monthly Leaderboard** (New)
- Resets on 1st of each month
- Top 100 players
- Prizes:
  - 1st: 2,000 coins + 👑 Monthly King badge
  - 2nd: 1,500 coins
  - 3rd: 1,000 coins
  - Top 10: 500 coins
  - Top 50: 200 coins

#### Implementation

**Service Layer:**
```csharp
// Services/LeaderboardService.cs
namespace VuaTiengViet.Services
{
    public class LeaderboardService
    {
        public void RecordScore(string email, int score, string difficulty)
        {
            var now = DateTime.UtcNow;
            var entry = new LeaderboardEntry
            {
                PlayerEmail = email,
                Score = score,
                Difficulty = difficulty,
                Period = "all_time",
                RecordedUtc = now
            };
            
            // Record for all relevant periods
            SaveLeaderboardEntry(entry);
            
            // Weekly
            entry.Period = "weekly";
            entry.WeekNumber = GetISOWeekNumber(now);
            entry.Year = now.Year;
            SaveLeaderboardEntry(entry);
            
            // Monthly
            entry.Period = "monthly";
            entry.MonthNumber = now.Month;
            SaveLeaderboardEntry(entry);
        }
        
        public List<LeaderboardEntry> GetLeaderboard(string period, string difficulty, int limit = 100);
        public void DistributeWeeklyRewards();
        public void DistributeMonthlyRewards();
        public int GetPlayerRank(string email, string period, string difficulty);
    }
}
```

**ViewModel Enhancement:**
```csharp
// ViewModels/LeaderBoardViewModel.cs
public class LeaderBoardViewModel : INotifyPropertyChanged
{
    private string _selectedPeriod = "all_time"; // "all_time", "weekly", "monthly"
    private string _selectedDifficulty = "Tất cả";
    
    public ObservableCollection<string> Periods { get; } = new()
    {
        "All Time",
        "This Week",
        "This Month"
    };
    
    public string SelectedPeriod
    {
        get => _selectedPeriod;
        set
        {
            if (_selectedPeriod != value)
            {
                _selectedPeriod = value;
                OnPropertyChanged();
                RefreshLeaderBoard();
            }
        }
    }
    
    public string TimeRemaining 
    { 
        get 
        {
            if (_selectedPeriod == "weekly")
                return GetTimeUntilNextMonday();
            else if (_selectedPeriod == "monthly")
                return GetTimeUntilNextMonth();
            return "N/A";
        } 
    }
}
```

**UI Enhancements:**
- Tab selector for period (All Time / Weekly / Monthly)
- Countdown timer for period reset
- Highlighted current player row
- Prize information display
- Historical rewards claim screen

**Automated Tasks:**
```csharp
// Services/ScheduledTasksService.cs
public class ScheduledTasksService
{
    private Timer _weeklyTimer;
    private Timer _monthlyTimer;
    
    public void Initialize()
    {
        // Check every hour for weekly reset
        _weeklyTimer = new Timer(_ => CheckWeeklyReset(), null, TimeSpan.Zero, TimeSpan.FromHours(1));
        
        // Check every hour for monthly reset
        _monthlyTimer = new Timer(_ => CheckMonthlyReset(), null, TimeSpan.Zero, TimeSpan.FromHours(1));
    }
    
    private void CheckWeeklyReset()
    {
        var now = DateTime.UtcNow;
        if (now.DayOfWeek == DayOfWeek.Monday && now.Hour == 0)
        {
            new LeaderboardService().DistributeWeeklyRewards();
        }
    }
}
```

---

## 🛍️ Phase 2: Monetization & Customization (Q2 2025)

### 2.1 Shop Store System 🏪

**Objective:** Provide coin-based economy with purchasable items for customization and gameplay advantages.

#### Database Schema
```sql
-- Shop items catalog
CREATE TABLE ShopItems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ItemKey TEXT UNIQUE NOT NULL,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    Category TEXT NOT NULL,             -- 'cosmetic', 'powerup', 'bundle'
    Type TEXT NOT NULL,                 -- 'avatar', 'theme', 'hint_pack', 'coin_multiplier'
    Price INTEGER NOT NULL,
    IsLimitedEdition INTEGER DEFAULT 0,
    AvailableFrom TEXT,                 -- Null = always available
    AvailableUntil TEXT,                -- Null = permanent
    Stock INTEGER DEFAULT -1,           -- -1 = unlimited
    PreviewImage TEXT,
    SortOrder INTEGER DEFAULT 0,
    CreatedUtc TEXT NOT NULL
);

-- Player inventory
CREATE TABLE PlayerInventory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PlayerEmail TEXT NOT NULL,
    ItemKey TEXT NOT NULL,
    Quantity INTEGER DEFAULT 1,
    PurchasedUtc TEXT NOT NULL,
    ExpiresUtc TEXT,                    -- For temporary items
    IsEquipped INTEGER DEFAULT 0,       -- For cosmetics
    FOREIGN KEY (PlayerEmail) REFERENCES PlayerData(Email),
    FOREIGN KEY (ItemKey) REFERENCES ShopItems(ItemKey),
    UNIQUE(PlayerEmail, ItemKey)
);

-- Purchase history
CREATE TABLE PurchaseHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PlayerEmail TEXT NOT NULL,
    ItemKey TEXT NOT NULL,
    Quantity INTEGER NOT NULL,
    TotalCost INTEGER NOT NULL,
    PurchasedUtc TEXT NOT NULL,
    FOREIGN KEY (PlayerEmail) REFERENCES PlayerData(Email),
    FOREIGN KEY (ItemKey) REFERENCES ShopItems(ItemKey)
);
```

#### Shop Categories

**1. Cosmetics 🎨**
- **Avatars/Profile Pictures**
  - Default avatars (free)
  - Themed avatars (100-500 coins)
  - Animated avatars (1,000 coins)
  
- **UI Themes**
  - Classic Theme (default)
  - Dark Mode (200 coins)
  - Neon Theme (300 coins)
  - Seasonal themes (500 coins)
  
- **Profile Frames**
  - Bronze frame (100 coins)
  - Silver frame (250 coins)
  - Gold frame (500 coins)
  - Animated frames (1,000 coins)

**2. Power-Ups ⚡**
- **Hint Packs**
  - 5 Hints: 100 coins
  - 10 Hints: 180 coins (10% discount)
  - 25 Hints: 400 coins (20% discount)
  
- **Boosters**
  - 2x Coin Multiplier (1 game): 150 coins
  - Time Freeze (10 seconds): 200 coins
  - 50/50 Answer Eliminator: 120 coins
  - Shield (1 wrong answer protection): 180 coins

**3. Bundles 📦**
- **Starter Pack**: 500 coins
  - 10 hints
  - 1 avatar
  - 1 theme
  
- **Premium Pack**: 1,500 coins
  - 25 hints
  - 3 avatars
  - All themes
  - 5x 2x multipliers
  
- **Seasonal Bundle**: 2,000 coins
  - Seasonal cosmetics
  - 50 hints
  - Special badges

#### Implementation

**C# Models:**
```csharp
// DomainModels/ShopItem.cs
namespace VuaTiengViet.DomainModels
{
    public class ShopItem
    {
        public int Id { get; set; }
        public string ItemKey { get; set; } = "";
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public ShopCategory Category { get; set; }
        public string Type { get; set; } = "";
        public int Price { get; set; }
        public bool IsLimitedEdition { get; set; }
        public DateTime? AvailableFrom { get; set; }
        public DateTime? AvailableUntil { get; set; }
        public int Stock { get; set; } = -1;
        public string PreviewImage { get; set; } = "";
        public int SortOrder { get; set; }
        public DateTime CreatedUtc { get; set; }
        
        public bool IsAvailable => 
            (AvailableFrom == null || DateTime.UtcNow >= AvailableFrom) &&
            (AvailableUntil == null || DateTime.UtcNow <= AvailableUntil) &&
            (Stock < 0 || Stock > 0);
    }
    
    public class InventoryItem
    {
        public int Id { get; set; }
        public string PlayerEmail { get; set; } = "";
        public string ItemKey { get; set; } = "";
        public int Quantity { get; set; }
        public DateTime PurchasedUtc { get; set; }
        public DateTime? ExpiresUtc { get; set; }
        public bool IsEquipped { get; set; }
        
        public bool IsActive => ExpiresUtc == null || DateTime.UtcNow < ExpiresUtc;
    }
    
    public enum ShopCategory
    {
        Cosmetic,
        PowerUp,
        Bundle
    }
}
```

**Service Layer:**
```csharp
// Services/ShopService.cs
namespace VuaTiengViet.Services
{
    public class ShopService
    {
        public List<ShopItem> GetAvailableItems(ShopCategory? category = null);
        public List<InventoryItem> GetPlayerInventory(string email);
        
        public PurchaseResult PurchaseItem(string email, string itemKey, int quantity = 1)
        {
            var player = _playerStore.GetByEmail(email);
            var item = GetItem(itemKey);
            var totalCost = item.Price * quantity;
            
            if (player.Coins < totalCost)
                return PurchaseResult.InsufficientFunds;
                
            if (!item.IsAvailable || (item.Stock > 0 && item.Stock < quantity))
                return PurchaseResult.ItemUnavailable;
            
            // Deduct coins
            player.Coins -= totalCost;
            _playerStore.Upsert(player);
            
            // Add to inventory
            AddToInventory(email, itemKey, quantity);
            
            // Record purchase
            RecordPurchase(email, itemKey, quantity, totalCost);
            
            return PurchaseResult.Success;
        }
        
        public void EquipCosmetic(string email, string itemKey);
        public void UnequipCosmetic(string email, string itemKey);
        public bool UseConsumable(string email, string itemKey);
    }
    
    public enum PurchaseResult
    {
        Success,
        InsufficientFunds,
        ItemUnavailable,
        AlreadyOwned,
        Error
    }
}
```

**ViewModel:**
```csharp
// ViewModels/ShopViewModel.cs
namespace VuaTiengViet.ViewModels
{
    public class ShopViewModel : INotifyPropertyChanged
    {
        private ShopCategory _selectedCategory = ShopCategory.Cosmetic;
        private ShopItem? _selectedItem;
        
        public ObservableCollection<ShopItem> ShopItems { get; }
        public ObservableCollection<InventoryItem> OwnedItems { get; }
        
        public int PlayerCoins => _player?.Coins ?? 0;
        
        public ICommand PurchaseCommand { get; }
        public ICommand EquipCommand { get; }
        public ICommand PreviewCommand { get; }
        
        private void Purchase()
        {
            if (_selectedItem == null) return;
            
            var result = _shopService.PurchaseItem(_player.Email, _selectedItem.ItemKey);
            
            switch (result)
            {
                case PurchaseResult.Success:
                    ShowSuccessMessage($"Purchased {_selectedItem.Name}!");
                    RefreshInventory();
                    RefreshPlayerCoins();
                    break;
                case PurchaseResult.InsufficientFunds:
                    ShowErrorMessage("Not enough coins!");
                    break;
                case PurchaseResult.ItemUnavailable:
                    ShowErrorMessage("Item is no longer available!");
                    break;
            }
        }
    }
}
```

**UI Design:**
- Grid layout with item cards
- Category tabs (Cosmetics, Power-Ups, Bundles)
- Item preview on hover
- Purchase confirmation dialog
- Inventory tab showing owned items
- "Featured" section for limited-time items
- Search/filter functionality

---

### 2.2 Seasonal Cosmetics 🌸❄️

**Objective:** Drive engagement through time-limited themed content.

#### Seasonal Themes

**Spring (March - May) 🌸**
- Cherry blossom avatar frames
- Pastel color themes
- Flower particle effects
- Special spring questions bundle

**Summer (June - August) ☀️**
- Beach/ocean themes
- Bright vibrant colors
- Sun/wave animations
- Summer vocabulary pack

**Autumn (September - November) 🍂**
- Falling leaves animations
- Warm color schemes
- Harvest themes
- Cultural festival questions

**Winter (December - February) ❄️**
- Snowflake effects
- Cool blue/white themes
- Holiday decorations
- Tet (Lunar New Year) special content

#### Implementation Strategy

**Auto-rotation System:**
```csharp
// Services/SeasonalContentService.cs
namespace VuaTiengViet.Services
{
    public class SeasonalContentService
    {
        public Season GetCurrentSeason()
        {
            var month = DateTime.UtcNow.Month;
            return month switch
            {
                3 or 4 or 5 => Season.Spring,
                6 or 7 or 8 => Season.Summer,
                9 or 10 or 11 => Season.Autumn,
                12 or 1 or 2 => Season.Winter,
                _ => Season.Spring
            };
        }
        
        public List<ShopItem> GetSeasonalItems(Season season)
        {
            return _shopService.GetAvailableItems()
                .Where(i => i.Type.Contains(season.ToString().ToLower()))
                .ToList();
        }
        
        public void ApplySeasonalTheme(Season season)
        {
            // Load seasonal resources
            var theme = GetSeasonalTheme(season);
            Application.Current.Resources.MergedDictionaries.Add(theme);
        }
    }
    
    public enum Season
    {
        Spring,
        Summer,
        Autumn,
        Winter
    }
}
```

**UI Elements:**
- Seasonal background images
- Themed particle effects (falling petals, snowflakes, etc.)
- Special loading screens
- Seasonal music/sound effects
- Limited-time shop banner

---

## 🎮 Phase 3: Advanced Engagement (Q2-Q3 2025)

### 3.1 Daily Quest System 📅

**Objective:** Encourage daily play through recurring missions.

#### Database Schema
```sql
CREATE TABLE DailyQuests (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    QuestKey TEXT UNIQUE NOT NULL,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    QuestType TEXT NOT NULL,            -- 'play_games', 'score_points', 'accuracy', 'difficulty'
    TargetValue INTEGER NOT NULL,
    RewardCoins INTEGER NOT NULL,
    RewardXP INTEGER DEFAULT 0,         -- Future: XP system
    Difficulty TEXT NOT NULL,           -- 'easy', 'medium', 'hard'
    IsActive INTEGER DEFAULT 1
);

CREATE TABLE PlayerDailyQuests (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PlayerEmail TEXT NOT NULL,
    QuestKey TEXT NOT NULL,
    Progress INTEGER DEFAULT 0,
    IsCompleted INTEGER DEFAULT 0,
    AssignedDate TEXT NOT NULL,         -- Date quest was assigned
    CompletedUtc TEXT,
    FOREIGN KEY (PlayerEmail) REFERENCES PlayerData(Email),
    FOREIGN KEY (QuestKey) REFERENCES DailyQuests(QuestKey)
);
```

#### Quest Types

**Daily Quests (3 per day):**
- Play 3 games (any difficulty): 50 coins
- Score 500 points total: 75 coins
- Achieve 80% accuracy in a game: 100 coins
- Complete a Hard difficulty game: 150 coins
- Use no hints in a game: 125 coins
- Answer 10 questions correctly in under 5 seconds: 100 coins

**Weekly Quests (3 per week):**
- Play 20 games: 300 coins
- Score 5,000 points total: 500 coins
- Win 10 games: 400 coins
- Complete all daily quests for 5 days: 600 coins

**Implementation:**
```csharp
// Services/QuestService.cs
public class QuestService
{
    public void AssignDailyQuests(string email)
    {
        var today = DateTime.UtcNow.Date;
        var existing = GetPlayerQuests(email, today);
        
        if (existing.Count == 0)
        {
            // Assign 3 random daily quests
            var quests = GetRandomQuests(3, "daily");
            foreach (var quest in quests)
            {
                AssignQuest(email, quest.QuestKey, today);
            }
        }
    }
    
    public void UpdateQuestProgress(string email, QuestType type, int value)
    {
        var quests = GetActivePlayerQuests(email)
            .Where(q => q.QuestType == type)
            .ToList();
            
        foreach (var quest in quests)
        {
            quest.Progress = Math.Min(quest.Progress + value, quest.TargetValue);
            
            if (quest.Progress >= quest.TargetValue && !quest.IsCompleted)
            {
                CompleteQuest(email, quest.QuestKey);
            }
        }
    }
    
    private void CompleteQuest(string email, string questKey)
    {
        // Mark as completed
        // Award rewards
        // Show notification
    }
}
```

---

### 3.2 Player Levels & XP System 📈

**Objective:** Long-term progression system beyond scores.

#### Database Extensions
```sql
ALTER TABLE PlayerData ADD COLUMN Level INTEGER DEFAULT 1;
ALTER TABLE PlayerData ADD COLUMN XP INTEGER DEFAULT 0;
ALTER TABLE PlayerData ADD COLUMN TotalGamesPlayed INTEGER DEFAULT 0;
```

#### XP Earning Mechanics
- Complete a game: 10 XP
- Answer correctly: 1 XP per question
- Win streak bonus: +5 XP per game in streak
- Daily quest: 20 XP
- Weekly quest: 100 XP
- Achievement unlock: 50-500 XP (based on tier)

#### Level Rewards
- **Level 5:** 100 coins, new avatar
- **Level 10:** 250 coins, new theme
- **Level 15:** 500 coins, special badge
- **Level 20:** 1,000 coins, exclusive cosmetic
- **Every 5 levels:** Coin reward increases

---

### 3.3 Social Features 👥

**Objective:** Build community and viral growth.

#### Features
- **Friend System:** Add friends, see their progress
- **Challenge System:** Send challenges to friends
- **Share Achievements:** Share on social media (future: integration)
- **Clan/Guild System:** Form groups, compete together
- **Private Leaderboards:** Compete with friends only

#### Database Schema
```sql
CREATE TABLE Friendships (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PlayerEmail TEXT NOT NULL,
    FriendEmail TEXT NOT NULL,
    Status TEXT NOT NULL,               -- 'pending', 'accepted', 'blocked'
    CreatedUtc TEXT NOT NULL,
    AcceptedUtc TEXT,
    FOREIGN KEY (PlayerEmail) REFERENCES PlayerData(Email),
    FOREIGN KEY (FriendEmail) REFERENCES PlayerData(Email)
);

CREATE TABLE Challenges (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ChallengerEmail TEXT NOT NULL,
    ChallengeeEmail TEXT NOT NULL,
    Difficulty TEXT NOT NULL,
    ChallengerScore INTEGER,
    ChallengeeScore INTEGER,
    Status TEXT NOT NULL,               -- 'pending', 'completed', 'expired'
    CreatedUtc TEXT NOT NULL,
    ExpiresUtc TEXT NOT NULL,
    FOREIGN KEY (ChallengerEmail) REFERENCES PlayerData(Email),
    FOREIGN KEY (ChallengeeEmail) REFERENCES PlayerData(Email)
);
```

---

## 🔧 Technical Improvements

### Performance Optimizations
- Implement caching for leaderboard queries
- Async/await for database operations
- Lazy loading for achievement images
- Connection pooling for SQLite

### Code Quality
- Unit test coverage (target: 70%+)
- Integration tests for game flows
- Code documentation (XML comments)
- Refactor large ViewModels

### Analytics
- Track user behavior (games played, time spent, etc.)
- A/B testing framework for features
- Crash reporting
- Performance monitoring

### Accessibility
- Screen reader support
- High contrast mode
- Keyboard navigation improvements
- Font size settings

---

## 📊 Success Metrics (KPIs)

| Metric | Current | Target (6 months) |
|--------|---------|-------------------|
| Daily Active Users (DAU) | - | 500+ |
| Average Session Time | - | 15+ minutes |
| Day 7 Retention | - | 40%+ |
| Day 30 Retention | - | 20%+ |
| Achievement Unlock Rate | - | 5+ per player |
| Shop Purchase Rate | - | 30% of players |
| Tutorial Completion | - | 80%+ |
| Weekly Leaderboard Participation | - | 60%+ |

---

## 💡 Additional Future Ideas

### Advanced Features (Q3-Q4 2025)
1. **Multiplayer Mode:** Real-time 1v1 battles
2. **Voice Questions:** Audio-based questions using NAudio
3. **Image Questions:** Visual vocabulary tests
4. **Story Mode:** Progressive difficulty campaign
5. **Custom Question Creator:** Players create and share questions
6. **Tournament System:** Scheduled competitive events
7. **Spectator Mode:** Watch top players compete
8. **Replay System:** Review past games

### Platform Expansion
1. **Mobile Version:** Xamarin or .NET MAUI port
2. **Web Version:** Blazor WebAssembly
3. **Cross-platform Sync:** Cloud save with Azure/Firebase

### Content Expansion
1. **More Question Categories:**
   - Vietnamese idioms (Thành ngữ)
   - Poetry (Thơ ca)
   - Grammar (Ngữ pháp)
   - Regional dialects
   - Historical facts

2. **Educational Mode:**
   - Detailed explanations for answers
   - Learning resources
   - Progress tracking by topic
   - Teacher dashboard for classroom use

---

## 🚧 Implementation Timeline

### Q1 2025 (Jan-Mar)
- ✅ Week 1-2: Achievement system database & backend
- ✅ Week 3-4: Achievement UI & testing
- ✅ Week 5-6: Tutorial system
- ✅ Week 7-8: Weekly/Monthly leaderboards
- ✅ Week 9-10: Testing & bug fixes
- ✅ Week 11-12: Release & monitoring

### Q2 2025 (Apr-Jun)
- Week 1-4: Shop system (backend + UI)
- Week 5-6: Seasonal cosmetics framework
- Week 7-8: Daily quest system
- Week 9-10: Integration testing
- Week 11-12: Release & user feedback

### Q3 2025 (Jul-Sep)
- Week 1-4: XP & leveling system
- Week 5-8: Social features (friends, challenges)
- Week 9-12: Polish & optimization

---

## 📝 Conclusion

This roadmap provides a comprehensive plan for VuaTiengViet's evolution from a solid trivia game into a feature-rich, engaging learning platform. The phased approach ensures:

1. **Quick Wins:** High-impact, low-effort features first (Tutorial, Achievements)
2. **Sustainable Growth:** Time-based competitions drive recurring engagement
3. **Monetization:** Coin economy creates retention loop
4. **Community:** Social features build viral growth potential

**Key Success Factors:**
- Maintain excellent UX throughout development
- Gather and act on user feedback
- Keep content fresh with seasonal updates
- Balance free and premium features
- Ensure performance remains excellent

**Next Steps:**
1. Review and approve roadmap
2. Create detailed technical specifications for Phase 1
3. Set up project management system (Jira/Trello)
4. Begin development sprint planning
5. Establish beta testing program

---

**Document Version:** 1.0  
**Last Updated:** January 24, 2025  
**Authors:** Development Team  
**Review Date:** Quarterly
