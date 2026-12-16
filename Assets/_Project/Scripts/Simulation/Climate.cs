using System;
using System.Collections.Generic;

namespace Formicarium.Simulation
{
    public enum HeaterMode
    {
        Off,
        Low,
        High
    }

    /// <summary>
    /// Humidity and temperature of the nest. The room follows a day/night cycle; a heat mat under
    /// the arena lifts both the nest and (more) the arena.
    /// </summary>
    public sealed class Climate
    {
        public const float RoomTemperatureMean = 20f;
        public const float RoomTemperatureSwing = 2.5f;
        public const float WaterAmount = 15f;

        /// <summary>Humidity lost per second at 21 °C, in percentage points.</summary>
        public const float BaseDryingPerSecond = 0.12f;

        /// <summary>Seconds for the nest to move ~63% of the way to its target temperature.</summary>
        public const float HeatTimeConstant = 60f;

        public Climate(float humidity, float temperature, HeaterMode heater = HeaterMode.Low)
        {
            Humidity = Math.Clamp(humidity, 0f, 100f);
            Temperature = temperature;
            Heater = heater;
            RoomTemperature = RoomTemperatureMean;
        }

        /// <summary>Relative humidity of the nest, 0–100 %.</summary>
        public float Humidity { get; private set; }

        /// <summary>Nest temperature in °C.</summary>
        public float Temperature { get; private set; }

        public float RoomTemperature { get; private set; }
        public HeaterMode Heater { get; private set; }

        /// <summary>The arena sits right on the heat mat, so it runs warmer than the nest.</summary>
        public float ArenaTemperature => Temperature + Heater switch
        {
            HeaterMode.Low => 2.5f,
            HeaterMode.High => 4.5f,
            _ => 0f
        };

        public static float HeaterBoost(HeaterMode mode) => mode switch
        {
            HeaterMode.Low => 4f,
            HeaterMode.High => 8f,
            _ => 0f
        };

        /// <param name="timeOfDay">0 = midnight, 0.5 = noon.</param>
        public void Tick(float dt, float timeOfDay)
        {
            RoomTemperature = RoomTemperatureMean + RoomTemperatureSwing * MathF.Sin(2f * MathF.PI * (timeOfDay - 0.25f));
            float target = RoomTemperature + HeaterBoost(Heater);
            Temperature += (target - Temperature) * (1f - MathF.Exp(-dt / HeatTimeConstant));

            float warmth = Math.Max(0.3f, 1f + (Temperature - 21f) * 0.06f);
            Humidity = Math.Clamp(Humidity - BaseDryingPerSecond * warmth * dt, 0f, 100f);
        }

        public void Water() => Humidity = Math.Min(100f, Humidity + WaterAmount);

        public void SetHeater(HeaterMode mode) => Heater = mode;
    }

    public enum ColonyMood
    {
        Thriving,
        Content,
        Stressed,
        Suffering
    }

    public enum CareIssue
    {
        TooDry,
        TooHumid,
        Mould,
        TooCold,
        TooHot,
        NoSeeds,
        Starving,
        Dirty
    }

    /// <summary>Care norms for Messor structor, matching the in-game gauges.</summary>
    public static class CareRules
    {
        public const float IdealHumidityMin = 50f;
        public const float IdealHumidityMax = 70f;
        public const float MouldHumidity = 85f;
        public const float DryLimit = 20f;
        public const float IdealTemperatureMin = 21f;
        public const float IdealTemperatureMax = 26f;
        public const float ColdLimit = 15f;
        public const float HeatLimit = 32f;
        public const float CleanEnough = 60f;
        public const float FilthLimit = 10f;

        /// <summary>1 inside the ideal range, falling to 0 when bone dry or soaking (mould).</summary>
        public static float HumidityScore(float humidity)
        {
            if (humidity < IdealHumidityMin)
                return Clamp01((humidity - DryLimit) / (IdealHumidityMin - DryLimit));
            if (humidity <= IdealHumidityMax)
                return 1f;
            if (humidity <= MouldHumidity)
                return 1f - 0.3f * (humidity - IdealHumidityMax) / (MouldHumidity - IdealHumidityMax);
            return 0.7f * Clamp01(1f - (humidity - MouldHumidity) / (100f - MouldHumidity));
        }

        public static float TemperatureScore(float temperature)
        {
            if (temperature < IdealTemperatureMin)
                return Clamp01((temperature - ColdLimit) / (IdealTemperatureMin - ColdLimit));
            if (temperature <= IdealTemperatureMax)
                return 1f;
            return Clamp01(1f - (temperature - IdealTemperatureMax) / (HeatLimit - IdealTemperatureMax));
        }

        public static float CleanlinessScore(float cleanliness)
        {
            if (cleanliness >= CleanEnough)
                return 1f;
            return Clamp01((cleanliness - FilthLimit) / (CleanEnough - FilthLimit));
        }

        static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
    }

    /// <summary>How well the colony is doing right now, from 0 (dying) to 1 (perfect).</summary>
    public readonly struct Wellbeing
    {
        Wellbeing(float humidity, float temperature, float food, float cleanliness, IReadOnlyList<CareIssue> issues)
        {
            Humidity = humidity;
            Temperature = temperature;
            Food = food;
            Cleanliness = cleanliness;
            Overall = Math.Min(Math.Min(humidity, temperature), Math.Min(food, cleanliness));
            Issues = issues;
            Mood = Overall >= 0.85f ? ColonyMood.Thriving
                : Overall >= 0.6f ? ColonyMood.Content
                : Overall >= 0.3f ? ColonyMood.Stressed
                : ColonyMood.Suffering;
        }

        public float Humidity { get; }
        public float Temperature { get; }
        public float Food { get; }
        public float Cleanliness { get; }
        public float Overall { get; }
        public ColonyMood Mood { get; }

        /// <summary>Current problems, most severe first.</summary>
        public IReadOnlyList<CareIssue> Issues { get; }

        public bool Has(CareIssue issue)
        {
            if (Issues == null)
                return false;
            foreach (var i in Issues)
                if (i == issue)
                    return true;
            return false;
        }

        public static Wellbeing Evaluate(Climate climate, int storedSeeds, float hunger, float cleanliness)
        {
            float humidity = CareRules.HumidityScore(climate.Humidity);
            float temperature = CareRules.TemperatureScore(climate.Temperature);
            float food = storedSeeds > 0 ? 1f : Math.Clamp(1f - hunger, 0f, 1f);
            float clean = CareRules.CleanlinessScore(cleanliness);

            var issues = new List<(float score, CareIssue issue)>();
            if (climate.Humidity < CareRules.IdealHumidityMin)
                issues.Add((humidity, CareIssue.TooDry));
            else if (climate.Humidity > CareRules.MouldHumidity)
                issues.Add((humidity, CareIssue.Mould));
            else if (climate.Humidity > CareRules.IdealHumidityMax)
                issues.Add((humidity, CareIssue.TooHumid));

            if (climate.Temperature < CareRules.IdealTemperatureMin)
                issues.Add((temperature, CareIssue.TooCold));
            else if (climate.Temperature > CareRules.IdealTemperatureMax)
                issues.Add((temperature, CareIssue.TooHot));

            if (storedSeeds == 0)
                issues.Add((food, hunger > 0.05f ? CareIssue.Starving : CareIssue.NoSeeds));

            if (cleanliness < CareRules.CleanEnough)
                issues.Add((clean, CareIssue.Dirty));

            issues.Sort((x, y) => x.score.CompareTo(y.score));
            var list = new List<CareIssue>(issues.Count);
            foreach (var entry in issues)
                list.Add(entry.issue);

            return new Wellbeing(humidity, temperature, food, clean, list);
        }
    }
}
