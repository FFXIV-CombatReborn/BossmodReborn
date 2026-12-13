namespace BossMod.Endwalker.Extreme.Ex3Endsigner;

// used both for single planets (elegeia) and successions (fatalism)
sealed class Planets(BossModule module) : BossComponent(module)
{
    private Actor? _head;
    private readonly List<WPos> _planetsFiery = [];
    private readonly List<WPos> _planetsAzure = [];

    private readonly AOEShapeCone _aoeHead = new(20f, 90f.Degrees());
    private readonly AOEShapeCircle _aoePlanet = new(30f);
    private const float _knockbackDistance = 25f;
    private const float _planetOffset = 19.8f; // == 14 * sqrt(2)

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_aoeHead.Check(actor.Position, _head))
        {
            hints.Add("GTFO from head aoe!");
        }
        if (_planetsFiery.Count > 0 && _aoePlanet.Check(actor.Position, _planetsFiery[0]))
        {
            hints.Add("GTFO from planet aoe!");
        }
        if (_planetsAzure.Count > 0)
        {
            var offsetLocation = Components.GenericKnockback.AwayFromSource(actor.Position, _planetsAzure[0], _knockbackDistance);
            if (!Arena.InBounds(offsetLocation))
            {
                hints.Add("About to be knocked into wall!");
            }
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        _aoeHead.Draw(Arena, _head);
        if (_planetsFiery.Count > 0)
        {
            _aoePlanet.Draw(Arena, _planetsFiery[0]);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_planetsAzure.Count > 0)
        {
            var offsetLocation = Components.GenericKnockback.AwayFromSource(pc.Position, _planetsAzure[0], _knockbackDistance);
            Arena.AddLine(pc.Position, offsetLocation, Colors.Danger);
            Arena.Actor(offsetLocation, pc.Rotation, Colors.Danger);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.DiairesisElegeia)
        {
            _head = caster;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (_head == caster)
        {
            _head = null;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.FatalismFieryStar1:
                AddPlanet(caster, false, true);
                break;
            case (uint)AID.FatalismFieryStar2:
            case (uint)AID.FieryStarVisual:
                AddPlanet(caster, false, false);
                break;
            case (uint)AID.FatalismAzureStar1:
                AddPlanet(caster, true, true);
                break;
            case (uint)AID.FatalismAzureStar2:
            case (uint)AID.AzureStarVisual:
                AddPlanet(caster, true, false);
                break;
            case (uint)AID.RubistellarCollision:
            case (uint)AID.FatalismRubistallarCollisionAOE:
                if (_planetsFiery.Count > 0)
                {
                    _planetsFiery.RemoveAt(0);
                }
                else
                {
                    ReportError("Unexpected fiery cast, no casters available");
                }

                break;
            case (uint)AID.CaerustellarCollision:
            case (uint)AID.FatalismCaerustallarCollisionAOE:
                if (_planetsAzure.Count > 0)
                {
                    _planetsAzure.RemoveAt(0);
                }
                else
                {
                    ReportError("Unexpected azure cast, no casters available");
                }

                break;
        }
    }

    private void AddPlanet(Actor caster, bool azure, bool firstOfPair)
    {
        var origin = Arena.Center + _planetOffset * caster.Rotation.ToDirection();
        var planets = azure ? _planetsAzure : _planetsFiery;
        var index = firstOfPair ? 0 : planets.Count;
        planets.Insert(index, origin);
    }
}
