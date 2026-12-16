using System;
using UnityEngine;

/// <summary>
/// Invokes an event so that an error in one listener is logged but doesn't stop the other listeners
/// (or the code that raised the event).
/// </summary>
public static class SafeEvents
{
    public static void Invoke<T>(Action<T> handlers, T argument)
    {
        if (handlers == null) return;

        foreach (Delegate d in handlers.GetInvocationList())
        {
            try
            {
                ((Action<T>)d)(argument);
            }
            catch (Exception e)
            {
                Debug.LogError($"Error in event listener {d.Method.DeclaringType?.Name}.{d.Method.Name}: {e.Message}");
                Debug.LogException(e);
            }
        }
    }
}
