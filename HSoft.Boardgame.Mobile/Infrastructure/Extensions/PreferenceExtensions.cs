using System.Text.Json;

namespace HSoft.Boardgame.Mobile.Infrastructure.Extensions
{
    public static class PreferenceExtensions
    {
        public static void SetObject<T>(this IPreferences preferences, string key, T value)
        {
            var json = JsonSerializer.Serialize(value);
            Preferences.Set(key, json);
        }

        public static T? GetObject<T>(this IPreferences preferences, string key)
        {
            var json = Preferences.Get(key, null);
            return json == null ? default(T) : JsonSerializer.Deserialize<T>(json);
        }

        public static void SetWithExpiration<T>(this IPreferences preferences, string key, T value, TimeSpan expiration)
        {
            var wrapper = new ExpirableValue<T>
            {
                Value = value,
                ExpirationDate = DateTime.UtcNow.Add(expiration)
            };

            var json = JsonSerializer.Serialize(wrapper);
            preferences.Set(key, json);
        }

        public static T GetWithExpiration<T>(this IPreferences preferences, string key)
        {
            var json = preferences.Get<string>(key, null);
            if (json == null) return default(T);

            try
            {
                var wrapper = JsonSerializer.Deserialize<ExpirableValue<T>>(json);
                if (wrapper.ExpirationDate >= DateTime.UtcNow)
                {
                    return wrapper.Value;
                }

                preferences.Remove(key);
                return default(T);
            }
            catch
            {
                return default(T);
            }
        }

        private class ExpirableValue<T>
        {
            public T Value { get; set; }
            public DateTime ExpirationDate { get; set; }
        }
    }
}
