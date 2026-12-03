using System;
using System.Reflection;
using HarmonyLib;

namespace Doorstop
{
	/// <summary>
	/// Ends a video's sound when its screen is torn down mid-play.
	///
	/// The game starts a video's audio as a separate FMOD one-shot, <c>vid_&lt;clip&gt;</c>
	/// (VideoScreen.PlayVideo), and ends it only in <c>VideoScreen.Stop()</c>. A dev boot
	/// auto-resumes a save (<c>AutoResumeSaveFile</c>) while the first-launch intro short is still
	/// playing; the scene change destroys the screen through <c>OnForcedCleanUp</c>, which releases
	/// the render texture and nothing else. The intro's sound then plays to its end over the loaded
	/// colony, and the tutorial-video mixer snapshot stays on. <c>Stop()</c> is also the only place
	/// the "intro seen" pref gets written (its <c>OnStop</c> callback), so that repeats every boot.
	///
	/// This prefix does the audio half of <c>Stop()</c> on that teardown path. It does not call
	/// <c>OnStop</c>: the callback belongs to a main menu that is being destroyed too.
	///
	/// FMOD is reached by reflection, so the assembly needs no FMODUnity reference.
	/// </summary>
	internal static class VideoAudioStop
	{
		private static FieldInfo snapshotField;
		private static FieldInfo handleField;

		internal static void Install(Harmony harmony)
		{
			MethodInfo cleanUp = AccessTools.Method(typeof(VideoScreen), "OnForcedCleanUp");
			snapshotField = AccessTools.Field(typeof(VideoScreen), "activeAudioSnapshot");
			handleField = AccessTools.Field(typeof(VideoScreen), "audioHandle");
			if (cleanUp == null || cleanUp.DeclaringType != typeof(VideoScreen) || snapshotField == null || handleField == null)
			{
				Entrypoint.Log("videoaudio: VideoScreen.OnForcedCleanUp, activeAudioSnapshot or audioHandle not found; video sound left alone");
				return;
			}
			harmony.Patch(cleanUp, prefix: new HarmonyMethod(AccessTools.Method(typeof(VideoAudioStop), nameof(Prefix))));
			Entrypoint.Log("videoaudio: a video's sound will stop when its screen is torn down");
		}

		private static void Prefix(VideoScreen __instance)
		{
			try
			{
				object snapshot = snapshotField.GetValue(__instance);
				object handle = handleField.GetValue(__instance);
				bool stopped = false;

				// AudioMixer.instance.Stop(activeAudioSnapshot), as VideoScreen.Stop() does.
				PropertyInfo isNull = snapshot.GetType().GetProperty("IsNull");
				if (isNull != null && !(bool)isNull.GetValue(snapshot, null) && AudioMixer.instance != null)
				{
					foreach (MethodInfo m in typeof(AudioMixer).GetMethods(BindingFlags.Public | BindingFlags.Instance))
					{
						ParameterInfo[] ps = m.GetParameters();
						if (m.Name == "Stop" && ps.Length == 2 && ps[0].ParameterType == snapshot.GetType())
						{
							m.Invoke(AudioMixer.instance, new object[] { snapshot, Enum.ToObject(ps[1].ParameterType, 1) });
							break;
						}
					}
				}

				// audioHandle.stop(IMMEDIATE): STOP_MODE is ALLOWFADEOUT = 0, IMMEDIATE = 1.
				MethodInfo isValid = handle.GetType().GetMethod("isValid", Type.EmptyTypes);
				if (isValid != null && (bool)isValid.Invoke(handle, null))
				{
					foreach (MethodInfo m in handle.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
					{
						ParameterInfo[] ps = m.GetParameters();
						if (m.Name == "stop" && ps.Length == 1 && ps[0].ParameterType.IsEnum)
						{
							m.Invoke(handle, new object[] { Enum.ToObject(ps[0].ParameterType, 1) });
							stopped = true;
							break;
						}
					}
				}
				if (stopped)
				{
					Entrypoint.Log("videoaudio: stopped the sound of a video whose screen was torn down");
				}
			}
			catch (Exception ex)
			{
				Entrypoint.Log("videoaudio: stop failed: " + ex);
			}
		}
	}
}
