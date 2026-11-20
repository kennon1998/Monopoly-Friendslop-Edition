using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// A themed building for each color property's city lot (a diner for Mediterranean, a capitol for States,
    /// a lighthouse for Atlantic...), from the Blender models in Art/CityModels/PropertyNN (child L0 to L5 per
    /// development level, built by Tools~/Blender/city_properties.py). Unowned buildings are drawn faded, mortgaged
    /// ones gray. Local space: the building stands on y = 0, centered on the lot, with its front facing local -Z.
    /// </summary>
    public sealed class PropertyModels
    {
        readonly CityModels library;
        bool faded, gray;

        public PropertyModels(CityModels cityModels) => library = cityModels;

        /// <summary>Builds the property's building into <paramref name="parent"/> and returns the height of its highest point.</summary>
        public float Build(Transform parent, int index, int level, bool mortgaged)
        {
            faded = level < 0;
            gray = mortgaged;
            var model = library.Spawn($"Property{index:00}", "L" + Mathf.Clamp(level, 0, 5), parent, Tone);
            return model != null ? CityModels.Top(model, parent) : 0f;
        }

        /// <summary>Unowned colors are washed out and mortgaged ones gray, so status reads at a glance.</summary>
        Color Tone(Color c) =>
            gray ? Color.Lerp(c, new Color(0.45f, 0.45f, 0.47f), 0.8f)
            : faded ? Color.Lerp(c, new Color(0.80f, 0.80f, 0.78f), 0.55f)
            : c;
    }
}
