using System;
using System.Collections.Generic;

namespace Formicarium.Simulation
{
    /// <summary>Humidity and temperature inside the formicarium.</summary>
    public sealed class Climate
    {
        public const float RoomTemperature = 21f;
        public const float MaxTemperature = 38f;
        public const float WaterAmount = 20f;
        public const float HeatAmount = 3f;

        /// <summary>Humidity lost per second at room temperature (percentage points).</summary>
        public const float BaseDryingPerSecond = 0.25f;

        /// <summary>Seconds for the heat-mat warmth to fall back by ~63% towards room temperature.</summary>
        public const float CoolingTimeConstant = 150f;

        public Climate(float humidity, float temperature)
        {
            Humidity = Math.Clamp(humidity, 0f, 100f);
            Temperature = temperature;
        }

        /// <summary>Relative humidity of the substrate, 0–100 %.</summary>
        public float Humidity { get; private set; }

        /// <summary>Nest temperature in °C.</summary>
        public float Temperature { get; private set; }

        public void Tick(float dt)
        {
            float warmth = Math.Max(0.3f, 1f + (Temperature - RoomTemperature) * 0.06f);
            Humidity = Math.Clamp(Humidity - BaseDryingPerSecond * warmth * dt, 0f, 100f);
            Temperature = RoomTemperature + (Temperature - RoomTemperature) * (float)Math.Exp(-dt / CoolingTimeConstant);
        }

        public void Water() => Humidity = Math.Min(100f, Humidity + WaterAmount);

        public void Heat() => Temperature = Math.Min(MaxTemperature, Temperature + HeatAmount);
    }

    public enum ColonyMood
    {
        Thriving,
        Content,
        Stressed,
        Suffering
    }

    /// <summary>Care thresholds for Messor structor, loosely based on keeper guidance.</summary>
    public static class CareRules
    {
        public const float IdealHumidityMin = 40f;
        public const float IdealHumidityMax = 70f;
        public const float MouldHumidity = 85f;
        public const float IdealTemperatureMin = 24f;
        public const float IdealTemperatureMax = 30f;
        public const float ColdLimit = 18f;
        public const float HeatLimit = 35f;

        /// <summary>1 inside the ideal range, falling to 0 when bone dry or soaking (mould).</summary>
        public static float HumidityScore(float humidity)
        {
            if (humidity < IdealHumidityMin)
                return Clamp01((humidity - 15f) / (IdealHumidityMin - 15f));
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

        static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
    }

    /// <summary>How well the colony is doing right now, from 0 (dying) to 1 (perfect).</summary>
    public readonly struct Wellbeing
    {
        Wellbeing(float humidity, float temperature, float food, IReadOnlyList<string> issues)
        {
            Humidity = humidity;
            Temperature = temperature;
            Food = food;
            Overall = Math.Min(humidity, Math.Min(temperature, food));
            Issues = issues;
            Mood = Overall >= 0.85f ? ColonyMood.Thriving
                : Overall >= 0.6f ? ColonyMood.Content
                : Overall >= 0.3f ? ColonyMood.Stressed
                : ColonyMood.Suffering;
        }

        public float Humidity { get; }
        public float Temperature { get; }
        public float Food { get; }
        public float Overall { get; }
        public ColonyMood Mood { get; }

        /// <summary>Short lower-case problems, e.g. "too dry", in order of severity.</summary>
        public IReadOnlyList<string> Issues { get; }

        public string MainIssue => Issues != null && Issues.Count > 0 ? Issues[0] : "poor conditions";

        public static Wellbeing Evaluate(Climate climate, int storedSeeds, float hunger)
        {
            float humidity = CareRules.HumidityScore(climate.Humidity);
            float temperature = CareRules.TemperatureScore(climate.Temperature);
            float food = storedSeeds > 0 ? 1f : Math.Clamp(1f - hunger, 0f, 1f);

            var issues = new List<(float score, string text)>();
            if (climate.Humidity < CareRules.IdealHumidityMin)
                issues.Add((humidity, "too dry"));
            else if (climate.Humidity > CareRules.MouldHumidity)
                issues.Add((humidity, "soaking wet (mould risk)"));
            else if (climate.Humidity > CareRules.IdealHumidityMax)
                issues.Add((humidity, "too humid"));

            if (climate.Temperature < CareRules.IdealTemperatureMin)
                issues.Add((temperature, "too cold"));
            else if (climate.Temperature > CareRules.IdealTemperatureMax)
                issues.Add((temperature, "too hot"));

            if (storedSeeds == 0)
                issues.Add((food, hunger > 0.05f ? "starving" : "out of seeds"));

            issues.Sort((x, y) => x.score.CompareTo(y.score));
            var texts = new List<string>(issues.Count);
            foreach (var issue in issues)
                texts.Add(issue.text);

            return new Wellbeing(humidity, temperature, food, texts);
        }
    }
}
