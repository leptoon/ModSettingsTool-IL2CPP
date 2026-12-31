using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using BepInEx.Configuration;
using UnityEngine;

namespace ModSettingsTool.Localization
{
    internal static class I18n
    {
        internal const string English = "en";
        internal const string ResourceName = "ModSettingsTool.Localization.LocalizationCatalog.json";

        private static readonly Dictionary<string, string> LocaleAliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["english"] = "en",
            ["en"] = "en",
            ["french"] = "fr",
            ["fr"] = "fr",
            ["italian"] = "it",
            ["it"] = "it",
            ["german"] = "de",
            ["de"] = "de",
            ["spanish"] = "es",
            ["spanish-spain"] = "es",
            ["spanish_spain"] = "es",
            ["es"] = "es",
            ["schinese"] = "zh-CN",
            ["simplifiedchinese"] = "zh-CN",
            ["chinesesimplified"] = "zh-CN",
            ["zh"] = "zh-CN",
            ["zh-cn"] = "zh-CN",
            ["zh-hans"] = "zh-CN",
            ["brazilian"] = "pt-BR",
            ["portuguese-brazil"] = "pt-BR",
            ["portuguese_brazil"] = "pt-BR",
            ["pt-br"] = "pt-BR",
            ["dutch"] = "nl",
            ["nl"] = "nl",
            ["japanese"] = "ja",
            ["ja"] = "ja",
            ["koreana"] = "ko",
            ["korean"] = "ko",
            ["ko"] = "ko",
            ["portuguese"] = "pt-PT",
            ["portuguese-portugal"] = "pt-PT",
            ["portuguese_portugal"] = "pt-PT",
            ["pt"] = "pt-PT",
            ["pt-pt"] = "pt-PT",
            ["russian"] = "ru",
            ["ru"] = "ru",
            ["turkish"] = "tr",
            ["tr"] = "tr",
            ["danish"] = "da",
            ["da"] = "da",
            ["finnish"] = "fi",
            ["fi"] = "fi",
            ["polish"] = "pl",
            ["pl"] = "pl",
            ["hungarian"] = "hu",
            ["hu"] = "hu",
            ["romanian"] = "ro",
            ["ro"] = "ro",
            ["czech"] = "cs",
            ["cs"] = "cs",
            ["lithuanian"] = "lt",
            ["lt"] = "lt",
        };

        private static Dictionary<string, Dictionary<string, string>> _catalog = new(StringComparer.OrdinalIgnoreCase);
        private static string _currentLocale = English;
        private static string _startupLocale = English;
        private static ConfigEntry<string>? _lastLocaleEntry;
        private static Stopwatch? _waitingForLocale;

        internal static string CurrentLocale => _currentLocale;
        internal static string StartupLocale => _startupLocale;

        internal static void Initialize(ConfigFile config)
        {
            _waitingForLocale = Stopwatch.StartNew();
            LoadCatalog();

            // Even a disabled plugin binds its config here. Unity's selected locale can wait
            // for work that only starts after plugin loading finishes.
            string source = "cache";
            string? raw = ModConfigDefinitions.ReadConfigString(config,
                ModConfigDefinitions.LocalizationSection, ModConfigDefinitions.LastDetectedLocaleKey);
            if (string.IsNullOrWhiteSpace(raw))
            {
                source = "legacy key";
                raw = ModConfigDefinitions.ReadConfigString(config,
                    ModConfigDefinitions.LegacyLocalizationSection, ModConfigDefinitions.LegacyLastDetectedLocaleKey);
            }
            if (string.IsNullOrWhiteSpace(raw))
            {
                source = "system";
                raw = TrySystemLanguage();
            }

            string? supported = ResolveLocale(raw);
            _startupLocale = _currentLocale = supported ?? English;
            if (supported == null) source = $"English fallback ({source})";
            Plugin.Logger.LogInfo($"[Locale] Startup language {_startupLocale} from {source}.");
        }

        internal static void AttachLastDetectedLocale(ConfigEntry<string> entry)
        {
            _lastLocaleEntry = entry;
        }

        internal static bool RefreshRuntimeLocale()
        {
            string? selected = TryReadyLocaleCode();
            if (string.IsNullOrWhiteSpace(selected)) return false;

            string? resolved = ResolveLocale(selected);
            if (_waitingForLocale != null)
            {
                Plugin.Logger.LogInfo($"[Locale] First ready game language {selected} ({resolved ?? "unsupported"}) after {_waitingForLocale.ElapsedMilliseconds} ms.");
                _waitingForLocale = null;
            }
            if (resolved == null) return false;
            bool changed = !string.Equals(resolved, _currentLocale, StringComparison.OrdinalIgnoreCase);
            if (changed)
                _currentLocale = resolved;
            PersistLocale(resolved);
            return changed;
        }

        internal static string T(string key, params (string Name, string Value)[] args)
        {
            string text = Lookup(_currentLocale, key) ?? Lookup(English, key) ?? key;
            for (int i = 0; i < args.Length; i++)
            {
                string token = "{" + args[i].Name + "}";
                text = text.Replace(token, args[i].Value ?? "");
            }
            return text;
        }

        internal static string StartupT(string key, params (string Name, string Value)[] args)
        {
            string text = Lookup(_startupLocale, key) ?? Lookup(English, key) ?? key;
            for (int i = 0; i < args.Length; i++)
            {
                string token = "{" + args[i].Name + "}";
                text = text.Replace(token, args[i].Value ?? "");
            }
            return text;
        }

        private static string? ResolveLocale(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            string normalized = raw.Trim().Replace('_', '-');
            normalized = normalized.Replace(" ", "").ToLowerInvariant();

            if (LocaleAliases.TryGetValue(normalized, out string? mapped) && IsSupported(mapped)) return mapped;
            if (IsSupported(raw)) return Canonical(raw);

            int dash = normalized.IndexOf('-');
            if (dash > 0)
            {
                string neutral = normalized.Substring(0, dash);
                if (LocaleAliases.TryGetValue(neutral, out mapped) && IsSupported(mapped)) return mapped;
                if (IsSupported(neutral)) return Canonical(neutral);
            }

            return null;
        }

        private static void LoadCatalog()
        {
            if (_catalog.Count > 0) return;
            try
            {
                Assembly asm = typeof(I18n).Assembly;
                using Stream? stream = asm.GetManifestResourceStream(ResourceName);
                if (stream == null) { _catalog[English] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); return; }
                using var reader = new StreamReader(stream);
                string json = reader.ReadToEnd();
                var data = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json);
                _catalog = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
                if (data != null)
                {
                    foreach (KeyValuePair<string, Dictionary<string, string>> locale in data)
                        _catalog[locale.Key] = new Dictionary<string, string>(locale.Value, StringComparer.OrdinalIgnoreCase);
                }
            }
            catch
            {
                _catalog = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
                {
                    [English] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
                };
            }
        }

        private static string? Lookup(string locale, string key)
        {
            if (_catalog.TryGetValue(locale, out Dictionary<string, string>? table) &&
                table.TryGetValue(key, out string? value) &&
                !string.IsNullOrEmpty(value))
                return value;
            return null;
        }

        private static bool IsSupported(string locale) => _catalog.ContainsKey(Canonical(locale));

        private static string Canonical(string locale)
        {
            foreach (string key in _catalog.Keys)
                if (string.Equals(key, locale, StringComparison.OrdinalIgnoreCase)) return key;
            return locale;
        }

        private static void PersistLocale(string locale)
        {
            try
            {
                if (_lastLocaleEntry == null || string.IsNullOrWhiteSpace(locale)) return;
                if (!string.Equals(_lastLocaleEntry.Value, locale, StringComparison.OrdinalIgnoreCase))
                    _lastLocaleEntry.Value = locale;
            }
            catch { }
        }

        private static string? TrySystemLanguage()
        {
            try { return Application.systemLanguage.ToString(); }
            catch { return null; }
        }

        private static string? TryReadyLocaleCode()
        {
            try
            {
                // The wrappers expose these two backing fields as properties. The public
                // locale accessors can create an instance, start loading or wait for it.
                Type? settingsType = Type.GetType("UnityEngine.Localization.Settings.LocalizationSettings, Unity.Localization");
                object? settings = settingsType?.GetProperty("s_Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                if (settings == null) return null;

                object? op = settingsType?.GetProperty("m_SelectedLocaleAsync")?.GetValue(settings);
                if (op == null) return null;
                // Invalid handles can report IsDone. Check the same handle all the way to Result.
                Type type = op.GetType();
                if (type.GetMethod("IsValid", Type.EmptyTypes)?.Invoke(op, null) is not true ||
                    type.GetProperty("IsDone")?.GetValue(op) is not true ||
                    type.GetProperty("Status")?.GetValue(op)?.ToString() != "Succeeded") return null;

                object? locale = type.GetProperty("Result")?.GetValue(op);
                object? identifier = locale?.GetType().GetProperty("Identifier")?.GetValue(locale);
                return identifier?.GetType().GetProperty("Code")?.GetValue(identifier) as string;
            }
            catch
            {
                return null;
            }
        }
    }
}
