namespace BossMod;

// matches FFXIVClientStructs.FFXIV.Client.Game.ActionType, with some custom additions
public enum ActionType : byte
{
    None = 0,
    Spell = 1, // CS renamed that to Action
    Item = 2,
    KeyItem = 3,
    Ability = 4,
    General = 5, // CS renamed that to GeneralAction
    Buddy = 6,
    MainCommand = 7,
    Companion = 8,
    CraftAction = 9,
    PetAction = 11,
    Mount = 13,
    PvPAction = 14,
    Waymark = 15, // CS renamed that to FieldMarker
    ChocoboRaceAbility = 16,
    ChocoboRaceItem = 17,
    SquadronAction = 19, // CS renamed that to BgcArmyAction
    Ornament = 20,

    // below are custom additions, these aren't proper actions from game's point of view, but it makes sense for us to treat them as such
    BozjaHolsterSlot0 = 0xE0, // id = BozjaHolsterID, use from holster to replace duty action 0
    BozjaHolsterSlot1 = 0xE1, // id = BozjaHolsterID, use from holster to replace duty action 1
    Pomander = 0xE2, // id = PomanderID
    Magicite = 0xE3, // id = slot (1-3)
    Crucible = 0xE4, // id = CrucibleID
}

public enum Positional { Any, Flank, Rear, Front }

// high byte is type, low 3 bytes is ID
public readonly struct ActionID(uint raw) : IEquatable<ActionID>
{
    public readonly uint Raw = raw;
    public readonly ActionType Type => (ActionType)(Raw >> 24);
    public readonly uint ID = raw & 0x00FFFFFFu;

    public ActionID(ActionType type, uint id) : this(((uint)type << 24) | id) { }

    public static implicit operator bool(ActionID x) => x.Raw != default;
    public static bool operator ==(ActionID left, ActionID right) => left.Raw == right.Raw;
    public static bool operator !=(ActionID left, ActionID right) => left.Raw != right.Raw;
    public override readonly string ToString() => $"{Type} {ID} '{Name()}'";
    private static readonly ConcurrentDictionary<uint, (float, string)> _spellCache = [];

    public readonly AID As<AID>() where AID : Enum => EnumCast.FromUInt32<AID>(ID);

    public readonly string Name() => Type switch
    {
        ActionType.Spell => GetSpellData(SpellId()).Name,
        ActionType.Item => $"{Service.LuminaRow<Lumina.Excel.Sheets.Item>(ID % 1000000u)?.Name ?? "<not found>"}{(ID > 1000000u ? " (HQ)" : "")}", // see Dalamud.Game.Text.SeStringHandling.Payloads.GetAdjustedId; TODO: id > 500000 is "collectible", >2000000 is "event" ??
        ActionType.BozjaHolsterSlot0 or ActionType.BozjaHolsterSlot1 => $"{(BozjaHolsterID)ID}",
        ActionType.PetAction => Service.LuminaRow<Lumina.Excel.Sheets.PetAction>(ID)?.Name.ToString() ?? "<not found>",
        ActionType.Crucible => Service.LuminaRow<Lumina.Excel.Sheets.XBMItem>(CrucibleItemID.GetXBMRow((CrucibleID)ID))?.Unknown2.ToString() ?? "<not found>",
        _ => ""
    };

    // see ActionManager.GetSpellIdForAction
    public readonly uint SpellId() => Type switch
    {
        ActionType.Spell => ID,
        ActionType.Item => Service.LuminaRow<Lumina.Excel.Sheets.Item>(ID % 500000u)?.ItemAction.ValueNullable?.Action.RowId ?? default,
        ActionType.KeyItem => Service.LuminaRow<Lumina.Excel.Sheets.EventItem>(ID)?.Action.RowId ?? default,
        ActionType.Ability => 2u, // 'interaction'
        ActionType.General => Service.LuminaRow<Lumina.Excel.Sheets.GeneralAction>(ID)?.Action.RowId ?? default, // note: duty action 1/2 (26/27) use special code
        ActionType.Mount => 4u, // 'mount'
        ActionType.Ornament => 20061u, // 'accessorize'
        _ => default
    };

    public readonly float CastTime() => Type switch
    {
        ActionType.Spell => GetSpellData(SpellId()).ExtraCastTime,
        _ => default
    };

    public readonly float CastTimeExtra() => GetSpellData(SpellId()).ExtraCastTime;

    public readonly bool IsCasted() => CastTime() > 0f;

    public static ActionID MakeSpell<AID>(AID id) where AID : Enum
    {
        var castID = EnumCast.ToUInt32(id);
        return castID != default ? new(ActionType.Spell, castID) : default;
    }

    public static ActionID MakeBozjaHolster(BozjaHolsterID id, int slot) => slot switch
    {
        0 => new(ActionType.BozjaHolsterSlot0, (uint)id),
        1 => new(ActionType.BozjaHolsterSlot1, (uint)id),
        _ => default
    };

    private static (float ExtraCastTime, string Name) GetSpellData(uint actionID)
    {
        if (_spellCache.TryGetValue(actionID, out var actionRow))
        {
            return actionRow;
        }

        var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(actionID);
        if (row == null)
        {
            return default;
        }

        var data = (row.Value.ExtraCastTime100ms * 0.1f, row.Value.Name.ToString());
        _spellCache.TryAdd(actionID, data);
        return data;
    }

    public readonly bool Equals(ActionID other) => this == other;
    public override readonly bool Equals(object? obj) => obj is ActionID other && Equals(other);
    public override readonly int GetHashCode() => Raw.GetHashCode();
}

internal static class EnumCast
{
    private static class Info<T> where T : Enum
    {
        public static readonly bool IsSigned = typeof(T) != typeof(Enum)
            && (Enum.GetUnderlyingType(typeof(T)) == typeof(sbyte)
                || Enum.GetUnderlyingType(typeof(T)) == typeof(short)
                || Enum.GetUnderlyingType(typeof(T)) == typeof(int)
                || Enum.GetUnderlyingType(typeof(T)) == typeof(long));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint ToUInt32<T>(T value) where T : Enum
    {
        if (typeof(T) == typeof(Enum))
        {
            return Convert.ToUInt32(value);
        }
        return Unsafe.SizeOf<T>() switch
        {
            1 => Info<T>.IsSigned ? (uint)Unsafe.As<T, sbyte>(ref value) : Unsafe.As<T, byte>(ref value),
            2 => Info<T>.IsSigned ? (uint)Unsafe.As<T, short>(ref value) : Unsafe.As<T, ushort>(ref value),
            4 => Unsafe.As<T, uint>(ref value),
            8 => (uint)Unsafe.As<T, ulong>(ref value),
            _ => throw new NotSupportedException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T FromUInt32<T>(uint value) where T : Enum
    {
        if (typeof(T) == typeof(Enum))
        {
            throw new NotSupportedException();
        }
        switch (Unsafe.SizeOf<T>())
        {
            case 1:
                var b = (byte)value;
                return Unsafe.As<byte, T>(ref b);
            case 2:
                var us = (ushort)value;
                return Unsafe.As<ushort, T>(ref us);
            case 4:
                return Unsafe.As<uint, T>(ref value);
            case 8:
                var ul = (ulong)value;
                return Unsafe.As<ulong, T>(ref ul);
            default:
                throw new NotSupportedException();
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int ToInt32<T>(T value) where T : Enum
    {
        if (typeof(T) == typeof(Enum))
        {
            return Convert.ToInt32(value);
        }
        return Unsafe.SizeOf<T>() switch
        {
            1 => Info<T>.IsSigned ? Unsafe.As<T, sbyte>(ref value) : Unsafe.As<T, byte>(ref value),
            2 => Info<T>.IsSigned ? Unsafe.As<T, short>(ref value) : Unsafe.As<T, ushort>(ref value),
            4 => Unsafe.As<T, int>(ref value),
            8 => (int)Unsafe.As<T, long>(ref value),
            _ => throw new NotSupportedException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T FromInt32<T>(int value) where T : Enum
    {
        if (typeof(T) == typeof(Enum))
        {
            throw new NotSupportedException();
        }
        switch (Unsafe.SizeOf<T>())
        {
            case 1:
                var sb = (sbyte)value;
                return Unsafe.As<sbyte, T>(ref sb);
            case 2:
                var s = (short)value;
                return Unsafe.As<short, T>(ref s);
            case 4:
                return Unsafe.As<int, T>(ref value);
            case 8:
                var l = (long)value;
                return Unsafe.As<long, T>(ref l);
            default:
                throw new NotSupportedException();
        }
    }
}
