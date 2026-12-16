using System.Linq;
using NUnit.Framework;

namespace Formicarium.Simulation.Tests
{
    public class ColonyTests
    {
        [Test]
        public void Climate_HeaterWarmsTheNest_AndWaterRaisesHumidity()
        {
            var off = new Climate(60f, 20f, HeaterMode.Off);
            var high = new Climate(60f, 20f, HeaterMode.High);
            for (int i = 0; i < 3000; i++)
            {
                off.Tick(0.1f, 0.5f);
                high.Tick(0.1f, 0.5f);
            }

            Assert.That(high.Temperature, Is.GreaterThan(off.Temperature + 6f));
            Assert.That(high.ArenaTemperature, Is.GreaterThan(high.Temperature));
            Assert.That(high.Humidity, Is.LessThan(off.Humidity), "a warm nest dries faster");

            float humidity = off.Humidity;
            off.Water();
            Assert.That(off.Humidity, Is.EqualTo(humidity + Climate.WaterAmount).Within(0.01f));
        }

        [Test]
        public void Climate_NightsAreColderThanDays()
        {
            var night = new Climate(60f, 20f, HeaterMode.Off);
            var noon = new Climate(60f, 20f, HeaterMode.Off);
            for (int i = 0; i < 3000; i++)
            {
                night.Tick(0.1f, 0f);
                noon.Tick(0.1f, 0.5f);
            }

            Assert.That(night.Temperature, Is.LessThan(CareRules.IdealTemperatureMin));
            Assert.That(noon.Temperature, Is.GreaterThan(night.Temperature + 3f));
        }

        [Test]
        public void Wellbeing_ReportsDryColdAndDirty()
        {
            var wellbeing = Wellbeing.Evaluate(new Climate(15f, 14f), storedSeeds: 5, hunger: 0f, cleanliness: 30f);

            Assert.That(wellbeing.Has(CareIssue.TooDry), Is.True);
            Assert.That(wellbeing.Has(CareIssue.TooCold), Is.True);
            Assert.That(wellbeing.Has(CareIssue.Dirty), Is.True);
            Assert.That(wellbeing.Mood, Is.EqualTo(ColonyMood.Suffering));
        }

        [Test]
        public void StarterColony_HasQueenTwelveWorkersBroodAndSeeds()
        {
            var colony = Colony.CreateStarter();

            Assert.That(colony.IsQueenAlive, Is.True);
            Assert.That(colony.WorkerCount, Is.EqualTo(12));
            Assert.That(colony.CountRole(AntRole.Nurse), Is.EqualTo(3));
            Assert.That(colony.CountRole(AntRole.Miller), Is.EqualTo(2));
            Assert.That(colony.CountRole(AntRole.Forager), Is.EqualTo(7));
            Assert.That(colony.Brood.Count, Is.GreaterThan(0));
            Assert.That(colony.StoredSeeds, Is.EqualTo(20));
            Assert.That(colony.FoodDays, Is.GreaterThan(1f));
            Assert.That(colony.Wellbeing.Mood, Is.EqualTo(ColonyMood.Thriving));
        }

        [Test]
        public void Foragers_CarryArenaSeedsIntoTheStore()
        {
            var colony = Colony.CreateStarter();
            colony.PlaceFood(FoodKind.Seeds);

            Simulate(colony, 120f, care: true);

            Assert.That(colony.TotalSeedsHarvested, Is.GreaterThan(5));
            foreach (var ant in colony.Ants)
                Assert.That(colony.Nest.Board.Contains(ant.Position), Is.True, $"ant {ant.Id} stays on the board");
            var forager = colony.Ants.First(a => a.Role == AntRole.Forager && a.Diary.Count > 0);
            Assert.That(forager.Diary.Any(d => d.Deed == AntDeed.BroughtSeed), Is.True);
        }

        [Test]
        public void Cricket_FeedsLarvae_ThenLeavesLeftoversToClean()
        {
            var colony = Colony.CreateStarter();
            colony.PlaceFood(FoodKind.Cricket);

            Simulate(colony, 200f, care: false, waterOnly: true);

            Assert.That(colony.HasLeftovers, Is.True, "a finished cricket leaves leftovers");
            float before = colony.Cleanliness;
            Simulate(colony, 30f, care: false, waterOnly: true);
            Assert.That(colony.Cleanliness, Is.LessThan(before), "leftovers make the nest dirtier");

            colony.Clean();
            Assert.That(colony.HasLeftovers, Is.False);
            Assert.That(colony.Cleanliness, Is.EqualTo(100f));
        }

        [Test]
        public void HoneyWater_GivesWorkersSugar()
        {
            var colony = Colony.CreateStarter();
            colony.PlaceFood(FoodKind.HoneyWater);

            Simulate(colony, 120f, care: true);

            Assert.That(colony.Sugar, Is.GreaterThan(0f));
        }

        [Test]
        public void WellCaredColony_Grows()
        {
            var colony = Colony.CreateStarter();
            int startWorkers = colony.WorkerCount;

            Simulate(colony, 900f, care: true);

            Assert.That(colony.IsQueenAlive, Is.True);
            Assert.That(colony.TotalBorn, Is.GreaterThan(5));
            Assert.That(colony.WorkerCount, Is.GreaterThan(startWorkers));
        }

        [Test]
        public void NeglectedColony_Suffers()
        {
            var colony = Colony.CreateStarter();
            colony.SetHeater(HeaterMode.Off);
            int startWorkers = colony.WorkerCount;

            Simulate(colony, 900f, care: false);

            Assert.That(colony.Wellbeing.Mood, Is.EqualTo(ColonyMood.Suffering));
            Assert.That(colony.Wellbeing.Has(CareIssue.TooDry), Is.True);
            Assert.That(colony.TotalDied, Is.GreaterThan(0));
            Assert.That(colony.WorkerCount, Is.LessThan(startWorkers));
        }

        [Test]
        public void EveryAnt_ReportsTaskProgress()
        {
            var colony = Colony.CreateStarter();
            colony.PlaceFood(FoodKind.Seeds);
            Simulate(colony, 30f, care: true);

            foreach (var ant in colony.Ants)
                Assert.That(ant.TaskProgress, Is.InRange(0f, 1f));
        }

        /// <summary>Ticks the colony like the game does; with care, behaves like an attentive keeper.</summary>
        static void Simulate(Colony colony, float seconds, bool care, bool waterOnly = false)
        {
            const float step = 0.1f;
            float sinceCare = 0f;
            for (float t = 0f; t < seconds; t += step)
            {
                colony.Tick(step);
                sinceCare += step;
                if (sinceCare < 5f)
                    continue;
                sinceCare = 0f;

                if ((care || waterOnly) && colony.Climate.Humidity < 58f)
                    colony.Water();
                if (!care)
                    continue;
                colony.SetHeater(HeaterMode.Low);
                if (colony.ArenaSeeds.Count < 5)
                    colony.PlaceFood(FoodKind.Seeds);
                if (colony.Cleanliness < 70f)
                    colony.Clean();
            }
        }
    }
}
