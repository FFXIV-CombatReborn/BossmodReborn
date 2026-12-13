using BossMod.AI;
using BossMod.Autorotation;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BossMod;

sealed partial class IPCProvider
{
    private void RegisterPresets(PlanManager autorotation, AIManager ai)
    {
        Register("Presets.Get", (string name) =>
        {
            var preset = ai.Presets.FindPresetByName(name);
            return preset != null ? JsonSerializer.Serialize(preset, _jsonOptions) : null;
        });
        Register("Presets.Create", (string presetSerialized, bool overwrite) =>
        {
            var node = JsonNode.Parse(presetSerialized, documentOptions: new JsonDocumentOptions() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            if (node == null)
            {
                return false;
            }

            // preset converter operates on array of presets; plan converter doesn't but expects an `Encounter` key in the object
            node = new JsonArray(node);

            var version = 0;
            var finfo = new FileInfo("<in-memory preset>");

            foreach (var conv in PlanPresetConverter.PresetSchema.Converters)
            {
                node = conv(node, version, finfo);
            }

            var p = node.AsArray()[0].Deserialize<Preset>(_jsonOptions);
            if (p == null)
            {
                return false;
            }

            var index = ai.Presets.UserPresets.FindIndex(x => x.Name == p.Name);
            if (index >= 0 && !overwrite)
            {
                return false;
            }

            ai.Presets.Modify(index, p);
            return true;
        });
        Register("Presets.Delete", (string name) =>
        {
            var index = ai.Presets.UserPresets.FindIndex(x => x.Name == name);
            if (index < 0)
            {
                return false;
            }

            ai.Presets.Modify(index, null);
            return true;
        });

        Register("Presets.GetActive", () => ai.Preset?.Name);
        Register("Presets.SetActive", (string name) =>
        {
            var preset = ai.Presets.FindPresetByName(name);
            if (preset == null)
            {
                return false;
            }

            autorotation.PlanSuspended = false;
            ai.SetPreset(preset, true);
            return true;
        });
        Register("Presets.ClearActive", () =>
        {
            if (ai.Preset == null && !autorotation.PlanSuspended)
            {
                return false;
            }

            autorotation.PlanSuspended = false;
            ai.SetPreset(null, true);
            return true;
        });
        Register("Presets.GetForceDisabled", () => autorotation.PlanSuspended);
        Register("Presets.SetForceDisabled", () =>
        {
            if (autorotation.PlanSuspended)
            {
                return false;
            }

            autorotation.PlanSuspended = true;
            return true;
        });

        bool addTransientStrategy(string presetName, string moduleTypeName, string trackName, string value, StrategyTarget target = StrategyTarget.Automatic, int targetParam = 0)
        {
            var mt = RotationModuleRegistry.FindType(moduleTypeName);
            if (mt == null || !RotationModuleRegistry.Modules.TryGetValue(mt, out var md))
            {
                return false;
            }

            var iTrack = md.Definition.Configs.FindIndex(td => td.InternalName == trackName);
            if (iTrack < 0)
            {
                return false;
            }

            StrategyValue tempValue;

            switch (md.Definition.Configs[iTrack])
            {
                case StrategyConfigTrack tr:
                    var iOpt = tr.Options.FindIndex(od => od.InternalName == value);
                    if (iOpt < 0)
                    {
                        return false;
                    }

                    tempValue = new StrategyValueTrack() { Option = iOpt, Target = target, TargetParam = targetParam };
                    break;
                case StrategyConfigFloat sc:
                    tempValue = new StrategyValueFloat() { Value = Math.Clamp(float.Parse(value), sc.MinValue, sc.MaxValue) };
                    break;
                case StrategyConfigInt si:
                    tempValue = new StrategyValueInt() { Value = Math.Clamp(long.Parse(value), si.MinValue, si.MaxValue) };
                    break;
                case var x:
                    throw new ArgumentException($"unhandled config type {x.GetType()}");
            }

            var ms = ai.Presets.FindPresetByName(presetName)?.Modules.Find(m => m.Type == mt);
            if (ms == null)
            {
                return false;
            }

            var setting = new Preset.ModuleSetting(default, iTrack, tempValue);
            var index = ms.TransientSettings.FindIndex(s => s.Track == iTrack);
            if (index < 0)
            {
                ms.TransientSettings.Add(setting);
            }
            else
            {
                ms.TransientSettings[index] = setting;
            }

            return true;
        }
        Register("Presets.AddTransientStrategy", (string presetName, string moduleTypeName, string trackName, string value) => addTransientStrategy(presetName, moduleTypeName, trackName, value));
        Register("Presets.AddTransientStrategyTargetEnemyOID", (string presetName, string moduleTypeName, string trackName, string value, int oid) => addTransientStrategy(presetName, moduleTypeName, trackName, value, StrategyTarget.EnemyByOID, oid));

        Register("Presets.ClearTransientStrategy", (string presetName, string moduleTypeName, string trackName) =>
        {
            var mt = RotationModuleRegistry.FindType(moduleTypeName);
            if (mt == null || !RotationModuleRegistry.Modules.TryGetValue(mt, out var md))
            {
                return false;
            }

            var iTrack = md.Definition.Configs.FindIndex(td => td.InternalName == trackName);
            if (iTrack < 0)
            {
                return false;
            }

            var ms = ai.Presets.FindPresetByName(presetName)?.Modules.Find(m => m.Type == mt);
            if (ms == null)
            {
                return false;
            }

            var index = ms.TransientSettings.FindIndex(s => s.Track == iTrack);
            if (index < 0)
            {
                return false;
            }

            ms.TransientSettings.RemoveAt(index);
            return true;
        });
        Register("Presets.ClearTransientModuleStrategies", (string presetName, string moduleTypeName) =>
        {
            var mt = RotationModuleRegistry.FindType(moduleTypeName);
            if (mt == null || !RotationModuleRegistry.Modules.TryGetValue(mt, out var md))
            {
                return false;
            }

            var ms = ai.Presets.FindPresetByName(presetName)?.Modules.Find(m => m.Type == mt);
            if (ms == null)
            {
                return false;
            }

            ms.TransientSettings.Clear();
            return true;
        });
        Register("Presets.ClearTransientPresetStrategies", (string presetName) =>
        {
            var preset = ai.Presets.FindPresetByName(presetName);
            if (preset == null)
            {
                return false;
            }

            foreach (var ms in preset.Modules)
            {
                ms.TransientSettings.Clear();
            }

            return true;
        });

        Register("AI.SetPreset", (string name) => ai.SetPreset(ai.FindPreset(name), true));
        Register("AI.GetPreset", () => ai.GetAIPreset);
    }
}
