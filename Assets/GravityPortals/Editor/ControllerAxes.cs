using GravityPortals;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Makes sure the Input Manager has the controller axes <see cref="GamepadInput"/> reads ("Pad1 Axis1" ...), and
/// that the template's joystick entries for Horizontal, Vertical and Jump are gone (GamepadInput handles those
/// now; left in, Y would jump and the stick would ignore the deadzone setting). Checks after every compile and
/// changes nothing when all is in place.
/// </summary>
[InitializeOnLoad]
public static class ControllerAxes
{
    static ControllerAxes()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) Ensure();
        };
    }

    /// <summary>The menu command: does the same, then checks that Unity can really read the axes and says so.</summary>
    [MenuItem("Tools/Gravity Portals/Add Controller Axes")]
    public static void Menu()
    {
        bool added = Ensure();
        string problem = null;
        try
        {
            for (int pad = 1; pad <= GamepadInput.MaxPads; pad++)
                for (int axis = 1; axis <= GamepadInput.AxisCount; axis++) Input.GetAxisRaw(GamepadInput.AxisName(pad, axis));
        }
        catch (System.ArgumentException e) { problem = e.Message; }

        var pads = new System.Collections.Generic.List<string>(Input.GetJoystickNames());
        pads.RemoveAll(string.IsNullOrEmpty);
        string message = problem != null
            ? "The axes are saved, but Unity isn't using them yet. Restart the Unity Editor.\n\n" + problem
            : (added ? "Controller axes added." : "The controller axes were already in place. Nothing to do.")
              + "\n\nControllers Unity sees now: " + (pads.Count > 0 ? string.Join(", ", pads) : "none");
        EditorUtility.DisplayDialog("Controller axes", message, "OK");
    }

    /// <summary>Adds what's missing; true if anything changed.</summary>
    static bool Ensure()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
        if (assets.Length == 0) return false;
        var so = new SerializedObject(assets[0]);
        var axes = so.FindProperty("m_Axes");
        var present = new System.Collections.Generic.HashSet<string>();
        bool changed = false;

        for (int i = axes.arraySize - 1; i >= 0; i--)
        {
            var a = axes.GetArrayElementAtIndex(i);
            string name = a.FindPropertyRelative("m_Name").stringValue;
            bool stick = (name == "Horizontal" || name == "Vertical") && a.FindPropertyRelative("type").intValue == 2;
            bool jump = name == "Jump" && a.FindPropertyRelative("positiveButton").stringValue.StartsWith("joystick");
            if (stick || jump) { axes.DeleteArrayElementAtIndex(i); changed = true; }
            else present.Add(name);
        }

        for (int pad = 1; pad <= GamepadInput.MaxPads; pad++)
            for (int axis = 1; axis <= GamepadInput.AxisCount; axis++)
            {
                string name = GamepadInput.AxisName(pad, axis);
                if (present.Contains(name)) continue;
                axes.arraySize++;
                var a = axes.GetArrayElementAtIndex(axes.arraySize - 1);
                a.FindPropertyRelative("m_Name").stringValue = name;
                foreach (string s in new[] { "descriptiveName", "descriptiveNegativeName", "negativeButton", "positiveButton", "altNegativeButton", "altPositiveButton" })
                    a.FindPropertyRelative(s).stringValue = "";
                a.FindPropertyRelative("gravity").floatValue = 0f;
                a.FindPropertyRelative("dead").floatValue = 0f;
                a.FindPropertyRelative("sensitivity").floatValue = 1f;
                a.FindPropertyRelative("snap").boolValue = false;
                a.FindPropertyRelative("invert").boolValue = false;
                a.FindPropertyRelative("type").intValue = 2; // joystick axis
                a.FindPropertyRelative("axis").intValue = axis - 1;
                a.FindPropertyRelative("joyNum").intValue = pad;
                changed = true;
            }

        if (!changed) return false;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("[Gamepad] Controller axes added to the Input Manager.");
        return true;
    }
}
