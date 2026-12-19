using System;
using System.Collections.Generic;
using LeftBehind.Core;

namespace LeftBehind.Simulation
{
    [Serializable]
    public struct ChronicleEntry
    {
        public int day;
        public string title;
        public string summary;

        public ChronicleEntry(int day, string title, string summary)
        {
            this.day = day;
            this.title = title;
            this.summary = summary;
        }
    }

    [Serializable]
    public struct HallOfFameRecord
    {
        public string characterName;
        public int finalAge;
        public int daysSurvived;
        public int legacyPoints;

        public HallOfFameRecord(string characterName, int finalAge, int daysSurvived, int legacyPoints)
        {
            this.characterName = characterName;
            this.finalAge = finalAge;
            this.daysSurvived = daysSurvived;
            this.legacyPoints = legacyPoints;
        }
    }

    // Note: Aging and retirement thresholds are unified under P6 calendar rules (CalendarRules.DaysPerYear = 120).
    // P17 owns chronicle milestones and Hall of Fame records.
    public sealed class LegacyChronicleService
    {
        public static int DaysPerYear => CalendarRules.DaysPerYear;
        public const int RetirementAge = 65;

        public int StartingAge { get; set; } = 22;
        public bool IsRetired { get; private set; }
        public int LegacyPoints { get; private set; }

        private readonly List<ChronicleEntry> _chronicle = new List<ChronicleEntry>();
        private readonly List<HallOfFameRecord> _hallOfFame = new List<HallOfFameRecord>();

        public int GetCurrentAge(int currentDay)
        {
            int d = currentDay < 1 ? 0 : (currentDay - 1);
            return StartingAge + (d / DaysPerYear);
        }

        public bool CanRetire(int currentDay) => !IsRetired && GetCurrentAge(currentDay) >= RetirementAge;

        public void RecordMilestone(int day, string title, string summary, int points = 10)
        {
            if (string.IsNullOrWhiteSpace(title)) return;
            _chronicle.Add(new ChronicleEntry(Math.Max(1, day), title, summary ?? string.Empty));
            LegacyPoints += Math.Max(0, points);
        }

        public bool TryRetire(string characterName, int currentDay, out HallOfFameRecord record)
        {
            record = default;
            if (string.IsNullOrWhiteSpace(characterName) || !CanRetire(currentDay))
                return false;

            IsRetired = true;
            record = new HallOfFameRecord(characterName, GetCurrentAge(currentDay), Math.Max(1, currentDay), LegacyPoints);
            _hallOfFame.Add(record);
            _chronicle.Add(new ChronicleEntry(Math.Max(1, currentDay), "은퇴", $"{characterName}, 유산 점수 {LegacyPoints}"));
            return true;
        }

        public ChronicleEntry[] CaptureChronicle() => _chronicle.ToArray();
        public HallOfFameRecord[] CaptureHallOfFame() => _hallOfFame.ToArray();

        public static bool IsValidSnapshot(ChronicleEntry[] chronicle, HallOfFameRecord[] hallOfFame, int legacyPoints)
        {
            return chronicle != null && hallOfFame != null && legacyPoints >= 0;
        }

        public bool TryRestore(ChronicleEntry[] chronicle, HallOfFameRecord[] hallOfFame, bool retired, int legacyPoints)
        {
            if (!IsValidSnapshot(chronicle, hallOfFame, legacyPoints)) return false;
            _chronicle.Clear();
            _chronicle.AddRange(chronicle);
            _hallOfFame.Clear();
            _hallOfFame.AddRange(hallOfFame);
            IsRetired = retired;
            LegacyPoints = legacyPoints;
            return true;
        }
    }
}
