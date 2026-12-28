namespace FgwtCockpit.Widget.State;

/// <summary>The value an action is known to change: those of the website's telemetry.ts, and the toggles of the same things.</summary>
internal static class ActionStates
{
    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["v_deploy_landing_system"] = "telemetry.gear",
        ["v_retract_landing_system"] = "telemetry.gear",
        ["v_toggle_landing_system"] = "telemetry.gear",
        ["v_lights"] = "telemetry.lights",
        ["v_lights_on"] = "telemetry.lights",
        ["v_lights_off"] = "telemetry.lights",
        ["v_light_amplification_toggle"] = FrameValues.LightAmplification,
        ["v_light_amplification_on"] = FrameValues.LightAmplification,
        ["v_light_amplification_off"] = FrameValues.LightAmplification,
        ["v_flightready"] = "telemetry.engines",
        ["v_master_mode_cycle"] = "telemetry.masterMode",
        ["v_master_mode_set_scm"] = "telemetry.masterMode",
        ["v_master_mode_set_nav"] = "telemetry.masterMode",
        ["v_open_all_doors"] = "telemetry.doorsOpen",
        ["v_close_all_doors"] = "telemetry.doorsOpen",
        ["v_toggle_all_doors"] = "telemetry.doorsOpen",
        ["v_lock_all_doors"] = "telemetry.doorsLocked",
        ["v_unlock_all_doors"] = "telemetry.doorsLocked",
        ["v_toggle_all_doorlocks"] = "telemetry.doorsLocked",
        ["v_set_quantum_mode"] = "telemetry.quantumState",
        ["v_toggle_qdrive_engagement"] = "telemetry.quantumState",
    };

    public static string? Of(string? action) => action is not null && Names.TryGetValue(action, out string name) ? name : null;
}
