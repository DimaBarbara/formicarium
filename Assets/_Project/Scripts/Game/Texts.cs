using Formicarium.Simulation;

namespace Formicarium.Game
{
    /// <summary>All player-facing words, in Ukrainian like the mockups. The simulation itself only produces enums and numbers.</summary>
    public static class Texts
    {
        public const string ColonyName = "Жнива";
        public const string Species = "Messor structor";
        public const string Summer = "Літо";

        /// <summary>Cosmetic for now: the day the colony would go into winter rest.</summary>
        public const int HibernationDay = 40;

        /// <summary>Ukrainian plural: 1 робітниця, 2 робітниці, 5 робітниць.</summary>
        public static string Plural(int n, string one, string few, string many)
        {
            int n100 = n % 100, n10 = n % 10;
            if (n100 >= 11 && n100 <= 14)
                return many;
            if (n10 == 1)
                return one;
            if (n10 >= 2 && n10 <= 4)
                return few;
            return many;
        }

        public static string Count(int n, string one, string few, string many) => $"{n} {Plural(n, one, few, many)}";

        public static string Days(int n) => Count(n, "день", "дні", "днів");

        public static string Workers(int n) => Plural(n, "робітниця", "робітниці", "робітниць");

        public static string Clock(float time)
        {
            float hours = (time / Colony.DayLength * 24f + Colony.ClockStartHours) % 24f;
            int h = (int)hours;
            int m = (int)((hours - h) * 60f);
            return $"{h:00}:{m:00}";
        }

        // ---------------------------------------------------------------- ants

        public static string AntTitle(Ant ant)
        {
            if (!string.IsNullOrEmpty(ant.Nickname))
                return ant.Nickname;
            return ant.Role == AntRole.Queen ? "Матка" : $"Робітниця №{ant.Id}";
        }

        public static string Role(AntRole role) => role switch
        {
            AntRole.Queen => "матка",
            AntRole.Nurse => "нянька",
            AntRole.Miller => "мельниця",
            _ => "збирачка"
        };

        static string RoleInstrumental(AntRole role) => role switch
        {
            AntRole.Nurse => "нянькою",
            AntRole.Miller => "мельницею",
            _ => "збирачкою"
        };

        public static string SizeTag(Ant ant)
        {
            if (ant.Role == AntRole.Queen)
                return "матка колонії";
            if (ant.IsMajor)
                return "мажор, голова XL";
            return ant.Size > 0.97f ? "медія" : "мінор, дрібна";
        }

        public static int SizeMillimetres(Ant ant) =>
            ant.Role == AntRole.Queen ? 15 : (int)System.Math.Round(4f + (ant.Size - 0.85f) / 0.3f * 6f);

        public static string Age(Ant ant)
        {
            int days = (int)(ant.Age / Colony.DayLength);
            return days < 1 ? "менше дня" : Days(days);
        }

        public static string ChamberName(Chamber c, Ant viewer = null) => c.Type switch
        {
            ChamberType.Entrance => "вхідна камера",
            ChamberType.QueenChamber => "царська камера",
            ChamberType.Nursery => "розплідник",
            ChamberType.SeedStore => viewer != null && viewer.Role == AntRole.Miller ? "камера-млин" : "комора з насінням",
            ChamberType.Arena => "арена",
            _ => $"камера {c.Id + 1}"
        };

        public static string ChamberWithLevel(Chamber c, Ant viewer) =>
            c.Type == ChamberType.Arena ? "арена" : $"{ChamberName(c, viewer)} · {c.Row + 1} рівень";

        static string In(Chamber c) => c.Type switch
        {
            ChamberType.Entrance => "у вхідній камері",
            ChamberType.QueenChamber => "у царській камері",
            ChamberType.Nursery => "у розпліднику",
            ChamberType.SeedStore => "у коморі",
            ChamberType.Arena => "на арені",
            _ => $"у камері {c.Id + 1}"
        };

        static string To(Chamber c) => c.Type switch
        {
            ChamberType.Entrance => "до вхідної камери",
            ChamberType.QueenChamber => "до царської камери",
            ChamberType.Nursery => "до розплідника",
            ChamberType.SeedStore => "до комори",
            ChamberType.Arena => "на арену",
            _ => $"до камери {c.Id + 1}"
        };

        /// <summary>What the ant is doing right now, lower case ("розгризає насінину").</summary>
        public static string Activity(Colony colony, Ant ant)
        {
            var nest = colony.Nest;
            string text = ant.Task switch
            {
                AntTask.LayingEggs => "відкладає яйце",
                AntTask.Resting when ant.Role == AntRole.Queen => "відпочиває біля яєць",
                AntTask.Resting => "відпочиває " + In(nest.Get(ant.ChamberId)),
                AntTask.Walking => "іде " + To(nest.Get(ant.TargetChamberId)),
                AntTask.GoingToSeed => ant.ChamberId == nest.Arena.Id ? "підходить до насінини" : "іде на арену по насіння",
                AntTask.CarryingSeed => "несе насінину в комору",
                AntTask.StoringSeed => "складає насінину в комору",
                AntTask.Patrolling => "шукає насіння на арені",
                AntTask.MillingSeed => ant.IsMoving ? "іде в камеру-млин" : "розгризає насінину",
                AntTask.FetchingFood => "іде в комору по «хліб»",
                AntTask.FeedingBrood => "годує личинок",
                AntTask.TendingBrood => "доглядає яйця й личинок",
                AntTask.GoingToCricket => "іде до цвіркуна",
                AntTask.CarryingProtein => "несе личинкам шматочок цвіркуна",
                AntTask.GoingToHoney => "іде до медової води",
                AntTask.DrinkingHoney => "пʼє медову воду",
                _ => "вирішує, що робити"
            };
            return ant.Health < 0.35f ? text + " (ослабла)" : text;
        }

        /// <summary>Short form for the map label, e.g. "№17 меле насіння".</summary>
        public static string MapLabel(Colony colony, Ant ant)
        {
            string who = ant.Role == AntRole.Queen ? "Матка" : string.IsNullOrEmpty(ant.Nickname) ? $"№{ant.Id}" : ant.Nickname;
            string what = ant.Task switch
            {
                AntTask.MillingSeed when !ant.IsMoving => "меле насіння",
                AntTask.CarryingSeed => "несе насінину",
                AntTask.GoingToSeed => "по насіння",
                AntTask.Patrolling => "шукає насіння",
                AntTask.FeedingBrood => "годує личинок",
                AntTask.TendingBrood => "доглядає розплід",
                AntTask.CarryingProtein => "несе білок",
                AntTask.DrinkingHoney => "пʼє мед",
                AntTask.LayingEggs => "відкладає яйце",
                AntTask.Resting => "відпочиває",
                _ => "в дорозі"
            };
            return $"{who} {what}";
        }

        public static string Fact(Ant ant) => ant.Task switch
        {
            AntTask.MillingSeed => "З розжованого насіння жнеці роблять «мурашиний хліб» і годують ним личинок.",
            AntTask.GoingToSeed or AntTask.CarryingSeed or AntTask.StoringSeed or AntTask.Patrolling =>
                "Жнеці не їдять насіння одразу: спершу складають його в сухі комори про запас.",
            AntTask.FetchingFood or AntTask.FeedingBrood => "Личинки не гризуть насіння самі: няньки годують їх «хлібом» з рота в рот.",
            AntTask.TendingBrood => "Няньки весь час облизують яйця й личинок, щоб на них не завелася пліснява.",
            AntTask.GoingToCricket or AntTask.CarryingProtein => "Для росту личинкам потрібен білок — шматочки комах.",
            AntTask.GoingToHoney or AntTask.DrinkingHoney => "Солодка вода дає робітницям енергію для довгих походів.",
            AntTask.LayingEggs => "Матка жнеців може прожити понад 20 років і відкласти тисячі яєць.",
            _ when ant.Role == AntRole.Queen => "Матка жнеців може прожити понад 20 років і відкласти тисячі яєць.",
            _ => "Більшість часу робітниці відпочивають — так колонія береже сили."
        };

        public static string Diary(DiaryEntry e) => e.Deed switch
        {
            AntDeed.Eclosed => "Вилупилася з лялечки",
            AntDeed.BroughtSeed => $"Принесла з арени {Count(e.Count, "насінину", "насінини", "насінин")}",
            AntDeed.MilledSeed => e.Count == 1 ? "Розгризла насінину в камері-млині" : $"Розгризла {Count(e.Count, "насінину", "насінини", "насінин")}",
            AntDeed.FedLarvae => e.Count == 1 ? "Нагодувала личинок" : $"Нагодувала личинок {Count(e.Count, "раз", "рази", "разів")}",
            AntDeed.TendedBrood => "Доглядала яйця й личинок",
            AntDeed.BroughtProtein => $"Принесла личинкам {Count(e.Count, "шматочок", "шматочки", "шматочків")} цвіркуна",
            AntDeed.DrankHoney => "Попила медової води",
            AntDeed.LaidEggs => $"Відклала {Count(e.Count, "яйце", "яйця", "яєць")}",
            _ => ""
        };

        // ---------------------------------------------------------------- colony

        public static string Issue(CareIssue issue) => issue switch
        {
            CareIssue.TooDry => "у гнізді сухо",
            CareIssue.TooHumid => "забагато вологи",
            CareIssue.Mould => "ризик плісняви",
            CareIssue.TooCold => "холодно",
            CareIssue.TooHot => "спекотно",
            CareIssue.NoSeeds => "комори порожні",
            CareIssue.Starving => "колонія голодує",
            _ => "брудно"
        };

        public static string Heater(HeaterMode mode) => mode switch
        {
            HeaterMode.Off => "Вимк",
            HeaterMode.Low => "Слабо",
            _ => "Сильно"
        };

        public static string Food(FoodKind kind) => kind switch
        {
            FoodKind.Seeds => "Насіння",
            FoodKind.Cricket => "Цвіркун",
            _ => "Мед. вода"
        };

        public static string FoodNote(FoodKind kind) => kind switch
        {
            FoodKind.Seeds => $"×{Colony.SeedsPerPortion}",
            FoodKind.Cricket => "білок",
            _ => "цукор"
        };

        public static string Event(Colony colony, ColonyEvent e)
        {
            switch (e.Kind)
            {
                case ColonyEventKind.Founded:
                    return $"Колонія заселилася у формікарій: матка і {e.Value} {Workers(e.Value)}.";
                case ColonyEventKind.Watered:
                    return $"Ти долив води. Вологість {e.Value}%.";
                case ColonyEventKind.HeaterChanged:
                    return $"Нагрівач під ареною: {Heater((HeaterMode)e.Value).ToLowerInvariant()}.";
                case ColonyEventKind.FoodPlaced:
                    return (FoodKind)e.Value switch
                    {
                        FoodKind.Seeds => $"На арені {Count(Colony.SeedsPerPortion, "насінина", "насінини", "насінин")}.",
                        FoodKind.Cricket => "На арені цвіркун — білок для личинок.",
                        _ => "На арені медова вода."
                    };
                case ColonyEventKind.Cleaned:
                    return "Ти прибрав смітник і залишки. Чистота 100%.";
                case ColonyEventKind.CricketEaten:
                    return "Від цвіркуна лишилися тільки залишки. Прибери їх.";
                case ColonyEventKind.WorkerEclosed:
                    return $"Нова робітниця №{e.AntId} вилупилася і стала {RoleInstrumental((AntRole)e.Value)}.";
                case ColonyEventKind.QueenDied:
                    return "Матка загинула. Без неї колонія не зростатиме.";
                case ColonyEventKind.WorkersDying:
                    return $"Робітниці гинуть: {Issue(e.Issue)}.";
                case ColonyEventKind.BroodDying:
                    return $"Гине розплід: {Issue(e.Issue)}.";
                default:
                    return Capitalise(Issue(e.Issue)) + ".";
            }
        }

        public static string Capitalise(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
