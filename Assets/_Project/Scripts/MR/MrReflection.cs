using System;
using System.Reflection;

namespace PCTrainer
{
    /// <summary>
    /// Безпечне встановлення полів/властивостей за назвою (через reflection).
    /// Потрібне для налаштувань Meta SDK, назви й видимість яких трохи змінюються між версіями пакета:
    /// так проєкт компілюється з будь-якою версією SDK, а якщо поле не знайдено — просто повертається false
    /// і в консолі з'являється підказка, що налаштувати вручну в Inspector.
    /// </summary>
    public static class MrReflection
    {
        const BindingFlags Flags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>Для enum-полів значення можна передавати рядком-назвою ("Underlay", "Required").</summary>
        public static bool TrySet(object target, string member, object value)
        {
            if (target == null) return false;
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                var field = t.GetField(member, Flags);
                if (field != null)
                    return Try(() => field.SetValue(target, Coerce(value, field.FieldType)));

                var prop = t.GetProperty(member, Flags);
                if (prop != null && prop.CanWrite)
                    return Try(() => prop.SetValue(target, Coerce(value, prop.PropertyType)));
            }
            return false;
        }

        static bool Try(Action action)
        {
            try { action(); return true; }
            catch (Exception) { return false; }
        }

        static object Coerce(object value, Type type)
        {
            if (type.IsEnum && value is string name) return Enum.Parse(type, name, true);
            return value;
        }
    }
}
