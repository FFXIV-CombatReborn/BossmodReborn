namespace BossMod.Heavensward.Extreme.Ex7Zurvan;

sealed class P2ExecratedWill(BossModule module) : Components.Adds(module, (uint)OID.ExecratedWill);
sealed class P2ExecratedWit(BossModule module) : Components.Adds(module, (uint)OID.ExecratedWit);
sealed class P2ExecratedWile(BossModule module) : Components.Adds(module, (uint)OID.ExecratedWile);
sealed class P2ExecratedThew(BossModule module) : Components.Adds(module, (uint)OID.ExecratedThew);

sealed class P2Comet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Comet, 4f);
sealed class P2MeracydianFear(BossModule module) : Components.CastGaze(module, (uint)AID.MeracydianFear);
