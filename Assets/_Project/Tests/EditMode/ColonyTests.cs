using NUnit.Framework;

namespace Formicarium.Simulation.Tests
{
    public class ColonyTests
    {
        [Test]
        public void Climate_DriesAndCoolsOverTime_CareRestoresIt()
        {
            var climate = new Climate(60f, 27f);

            for (int i = 0; i < 600; i++)
                climate.Tick(0.1f);

            Assert.That(climate.Humidity, Is.LessThan(50f));
            Assert.That(climate.Temperature, Is.LessThan(27f).And.GreaterThan(Climate.RoomTemperature));

            float humidity = climate.Humidity;
            float temperature = climate.Temperature;
            climate.Water();
            climate.Heat();

            Assert.That(climate.Humidity, Is.EqualTo(humidity + Climate.WaterAmount).Within(0.01f));
            Assert.That(climate.Temperature, Is.EqualTo(temperature + Climate.HeatAmount).Within(0.01f));
        }

        [Test]
        public void Wellbeing_ReportsDryAndCold()
        {
            var wellbeing = Wellbeing.Evaluate(new Climate(10f, 19f), storedSeeds: 5, hunger: 0f);

            Assert.That(wellbeing.Issues, Does.Contain("too dry"));
            Assert.That(wellbeing.Issues, Does.Contain("too cold"));
            Assert.That(wellbeing.Mood, Is.EqualTo(ColonyMood.Suffering));
        }

        [Test]
        public void StarterColony_HasQueenWorkersBroodAndSeeds()
        {
            var colony = Colony.CreateStarter();

            Assert.That(colony.IsQueenAlive, Is.True);
            Assert.That(colony.CountRole(AntRole.Nurse), Is.EqualTo(4));
            Assert.That(colony.CountRole(AntRole.Forager), Is.EqualTo(10));
            Assert.That(colony.Brood.Count, Is.GreaterThan(0));
            Assert.That(colony.StoredSeeds, Is.EqualTo(20));
            Assert.That(colony.Wellbeing.Mood, Is.EqualTo(ColonyMood.Thriving));
        }

        [Test]
        public void Foragers_CarryArenaSeedsIntoTheStore()
        {
            var colony = Colony.CreateStarter();
            colony.AddSeeds(12);

            Simulate(colony, 120f, care: true);

            Assert.That(colony.TotalSeedsHarvested, Is.GreaterThan(5));
            var nest = colony.Nest;
            var formicarium = new Rect2(nest.SubstrateRect.MinX, nest.SubstrateRect.MinY, nest.ArenaRect.MaxX, nest.ArenaRect.MaxY);
            foreach (var ant in colony.Ants)
                Assert.That(formicarium.Contains(ant.Position), Is.True, $"{ant.Name} stays inside the formicarium");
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
            int startWorkers = colony.WorkerCount;

            Simulate(colony, 900f, care: false);

            Assert.That(colony.Wellbeing.Mood, Is.EqualTo(ColonyMood.Suffering));
            Assert.That(colony.Wellbeing.Issues, Does.Contain("too dry"));
            Assert.That(colony.TotalDied, Is.GreaterThan(0));
            Assert.That(colony.WorkerCount, Is.LessThan(startWorkers));
        }

        [Test]
        public void EveryAnt_HasADescription()
        {
            var colony = Colony.CreateStarter();
            colony.AddSeeds(12);
            Simulate(colony, 30f, care: true);

            foreach (var ant in colony.Ants)
                Assert.That(colony.DescribeActivity(ant), Is.Not.Empty);
        }

        /// <summary>Ticks the colony like the game does; with care, behaves like an attentive keeper.</summary>
        static void Simulate(Colony colony, float seconds, bool care)
        {
            const float step = 0.1f;
            float sinceCare = 0f;
            for (float t = 0f; t < seconds; t += step)
            {
                colony.Tick(step);
                sinceCare += step;
                if (!care || sinceCare < 5f)
                    continue;

                sinceCare = 0f;
                if (colony.Climate.Humidity < 50f)
                    colony.Water();
                if (colony.Climate.Temperature < 26f)
                    colony.Heat();
                if (colony.ArenaSeeds.Count < 4)
                    colony.AddSeeds(12);
            }
        }
    }
}
