using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace HttpSiraStatus.Models
{
    /// <summary>
    /// A custom modifier registered through ModifiersCore (for example the BeatLeader speed modifiers).
    /// </summary>
    public sealed class CustomModifierInfo
    {
        public CustomModifierInfo(string id, string name, float multiplier)
        {
            this.Id = id;
            this.Name = name;
            this.Multiplier = multiplier;
        }

        public string Id { get; }
        public string Name { get; }
        public float Multiplier { get; }
    }

    /// <summary>
    /// Reads the enabled custom modifiers from ModifiersCore through reflection,
    /// so HttpSiraStatus keeps working when ModifiersCore (or BeatLeader) is not installed.
    /// </summary>
    internal static class CustomModifiersReader
    {
        private static bool s_initialized;
        private static PropertyInfo s_customModifiersProperty;
        private static MethodInfo s_getModifierStateMethod;
        private static PropertyInfo s_idProperty;
        private static PropertyInfo s_nameProperty;
        private static PropertyInfo s_multiplierProperty;

        /// <summary>
        /// Returns the custom modifiers that are currently enabled, or an empty list when ModifiersCore is unavailable.
        /// </summary>
        public static IReadOnlyList<CustomModifierInfo> GetEnabledModifiers()
        {
            if (!TryInitialize()) {
                return Array.Empty<CustomModifierInfo>();
            }

            var result = new List<CustomModifierInfo>();
            try {
                if (!(s_customModifiersProperty.GetValue(null) is IEnumerable modifiers)) {
                    return result;
                }
                foreach (var modifier in modifiers) {
                    if (modifier == null) {
                        continue;
                    }
                    var id = s_idProperty.GetValue(modifier) as string;
                    if (string.IsNullOrEmpty(id)) {
                        continue;
                    }
                    if (!(s_getModifierStateMethod.Invoke(null, new object[] { id }) is bool enabled) || !enabled) {
                        continue;
                    }
                    var name = s_nameProperty.GetValue(modifier) as string ?? id;
                    var multiplier = s_multiplierProperty.GetValue(modifier) is float value ? value : 0f;
                    result.Add(new CustomModifierInfo(id, name, multiplier));
                }
            }
            catch (Exception e) {
                Plugin.Logger.Warn($"Failed to read custom modifiers from ModifiersCore: {e}");
            }
            return result;
        }

        private static bool TryInitialize()
        {
            if (s_initialized) {
                return s_getModifierStateMethod != null;
            }
            s_initialized = true;

            try {
                Assembly assembly = null;
                foreach (var loaded in AppDomain.CurrentDomain.GetAssemblies()) {
                    if (loaded.GetName().Name == "ModifiersCore") {
                        assembly = loaded;
                        break;
                    }
                }
                var managerType = assembly?.GetType("ModifiersCore.ModifiersManager", false);
                var modifierType = assembly?.GetType("ModifiersCore.IModifier", false);
                if (managerType == null || modifierType == null) {
                    return false;
                }

                var customModifiers = managerType.GetProperty("CustomModifiers", BindingFlags.Public | BindingFlags.Static);
                var getModifierState = managerType.GetMethod("GetModifierState", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
                var id = modifierType.GetProperty("Id");
                var name = modifierType.GetProperty("Name");
                var multiplier = modifierType.GetProperty("Multiplier");
                if (customModifiers == null || getModifierState == null || id == null || name == null || multiplier == null) {
                    Plugin.Logger.Warn("ModifiersCore was found but its API does not match; custom modifiers will not be reported.");
                    return false;
                }

                s_customModifiersProperty = customModifiers;
                s_idProperty = id;
                s_nameProperty = name;
                s_multiplierProperty = multiplier;
                s_getModifierStateMethod = getModifierState;
                return true;
            }
            catch (Exception e) {
                Plugin.Logger.Warn($"Failed to bind to ModifiersCore: {e}");
                return false;
            }
        }
    }
}
