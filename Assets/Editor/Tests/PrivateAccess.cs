using System;
using System.Reflection;

// 本体のコードを変えずに、privateの処理や値をテストから扱うための補助
internal static class PrivateAccess
{
    private const BindingFlags Flags =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Call(object target, string name, params object[] args)
    {
        MethodInfo method = target.GetType().GetMethod(name, Flags);
        if (method == null) throw new MissingMethodException(target.GetType().Name, name);

        try
        {
            return method.Invoke(target, args);
        }
        catch (TargetInvocationException e)
        {
            // テストが本来の例外を検査できるようにする
            throw e.InnerException;
        }
    }

    public static void Set(object target, string name, object value)
    {
        // 基底クラスのprivateは、そのクラスから探さないと見つからない
        for (Type type = target.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, Flags);
            if (field == null) continue;
            field.SetValue(target, value);
            return;
        }
        throw new MissingFieldException(target.GetType().Name, name);
    }

    public static T Get<T>(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name, Flags);
        if (field == null) throw new MissingFieldException(target.GetType().Name, name);
        return (T)field.GetValue(target);
    }
}
