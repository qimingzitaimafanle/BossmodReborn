using BossMod;
using BossMod.Components;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

var hooks = Environment.GetEnvironmentVariable("DALAMUD_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    var file = Path.Combine(hooks, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};

Run();

static void Run()
{
    Service.Config.Initialize();
    var passed = 0;
    void Check(bool condition, [CallerArgumentExpression(nameof(condition))] string expression = "")
    {
        if (!condition)
            throw new InvalidOperationException(expression);
        ++passed;
    }

    using (var e = new Encounter(1328, 0x2126, 1.8f))
    {
        e.Hit(10841);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0);
        e.Advance(6);
        Check(e.Module.CalculateGlobalHints(e.Player).Count > 0 && e.AOEs.Length == 0);
        e.Hit(10774, e.Other);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0);
    }

    using (var e = new Encounter(1332, 0x2163, 3))
    {
        e.Cast(10730, 6, interruptible: true);
        Check(e.AI().FindEnemy(e.Boss)!.ShouldBeInterrupted);
        e.End();
        Check(!e.AI().FindEnemy(e.Boss)!.ShouldBeInterrupted);
        e.Cast(10731, 6, e.Other);
        var stack = e.Module.FindComponent<StackWithCastTargets>()!.Stacks.Single();
        Check(stack.Target == e.Other && stack.Radius == 8 && Math.Abs(e.In(stack.Activation) - 6) < 0.01);
        var zone = e.AI().ForbiddenZones.Single().Item1;
        Check(zone.Distance(e.Player.Position) < 0 && zone.Distance(e.Other.Position) > 0);
        e.End();
        Check(e.AI().ForbiddenZones.Count == 0);
        e.World.Execute(new ActorState.OpCombat(e.Other.InstanceID, true));
        e.Cast(10731, 6, e.Player);
        Check(e.AI().ForbiddenZones.Single().Item1.Distance(e.Other.Position) > 0);
        e.End();
        e.World.Execute(new PartyState.OpModify(1, new(2, e.Other.InstanceID, false)));
        e.Cast(10731, 6, e.Other);
        Check(e.AI().ForbiddenZones.Count == 1);
    }

    using (var e = new Encounter(1333, 0x2164, 2.4f))
    {
        // The aggro target is behind the boss, the player in front.
        var front = e.AI().ForbiddenZones.Single().Item1;
        Check(front.Distance(e.Player.Position) < 0 && front.Distance(e.Other.Position) > 0);
        e.Cast(10739, 1.5f, e.Player);
        Check(e.AI().ForbiddenZones.Count == 0 && e.AI().PredictedDamage.Single().Players[0]);
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count != 0);
        e.End();
        Check(e.AI().PredictedDamage.Count == 0);
        e.Cast(10741, 3, e.Other);
        Check(e.Module.FindComponent<SpreadFromCastTargets>()!.Spreads.Single().Target == e.Other);
        Check(e.AI().ForbiddenZones.Single().Item1.Distance(e.Other.Position) < 0);
        e.End();
        e.World.Execute(new ActorState.OpCombat(e.Other.InstanceID, true));
        e.Cast(10741, 3, e.Player);
        Check(e.AI().ForbiddenZones.Single().Item1.Distance(e.Other.Position) < 0);
        e.World.Execute(new ActorState.OpMove(e.Other.InstanceID, new(0, 0, 5, 0)));
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Any(h => h.Item2));
        e.World.Execute(new PartyState.OpModify(1, new(2, e.Other.InstanceID, false)));
        Check(e.AI().ForbiddenZones.Count == 1);
    }

    using (var e = new Encounter(1334, 0x2165, 4.9f))
    {
        e.World.Execute(new ActorState.OpTarget(e.Boss.InstanceID, e.Player.InstanceID));
        e.Hit(10846);
        Check(Math.Abs(e.In(e.AI().PredictedDamage.Single().Activation) - 2.2) < 0.01);
        e.Hit(10847, e.Player);
        e.Hit(10848);
        e.Hit(10846);
        Check(e.AI().PredictedDamage.Count == 0);
        e.Hit(10845, e.Player);
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 1);
        e.Cast(10846, 2, angle: MathF.PI);
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 0 && e.AOEs.Single().Check(e.Other.Position));
        e.End();
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, new(562, 0, e.World.FutureTime(2), e.Other.InstanceID)));
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 0);
        e.World.Execute(new ActorState.OpStatus(e.Player.InstanceID, 0, new(562, 0, e.World.FutureTime(2), e.Boss.InstanceID)));
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 1);
        e.Advance(2.1f);
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count == 0);
    }

    using (var e = new Encounter(1335, 0x2021, 3.4f))
    {
        e.Hit(10854, e.Other);
        Check(e.Module.CalculateGlobalHints(e.Player).Count > 0 && e.AOEs.Length == 0);
        e.World.Execute(new ActorState.OpTarget(e.Boss.InstanceID, e.Player.InstanceID));
        e.Hit(10853);
        Check(Math.Abs(e.In(e.AI().PredictedDamage.Single().Activation) - 2.9) < 0.01);
        e.Hit(10854, e.Player);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0 && e.AI().PredictedDamage.Count == 0);
    }

    using (var e = new Encounter(1336, 0x2022, 3.8f))
    {
        e.Cast(10858, 4);
        var aoes = e.AOEs.OrderBy(a => a.Activation).ToArray();
        Check(aoes.Length == 2 && aoes[0].Check(new(0, 14)) && !aoes[0].Check(new(0, -8)));
        Check(aoes[1].Check(new(0, -10)) && !aoes[1].Check(new(0, -12)));
        e.End();
        Check(e.AOEs.Length == 0);
        e.Cast(10858, 4);
        e.Advance(4);
        e.Hit(10858);
        e.End();
        Check(Math.Abs(e.In(e.AOEs.Single().Activation) - 2.45) < 0.01);
        e.Hit(10859);
        Check(e.AOEs.Length == 0);
        e.Hit(10856);
        Check(e.AI().PredictedDamage.Count == 0);
        e.World.Execute(new ActorState.OpTarget(e.Boss.InstanceID, e.Player.InstanceID));
        Check(e.AI().PredictedDamage.Single().Players[0]);
        e.Hit(10857, e.Player);
        Check(e.AI().PredictedDamage.Count == 0);
        e.Hit(10855, e.Player);
        e.World.Execute(new ActorState.OpTarget(e.Boss.InstanceID, e.Other.InstanceID));
        e.World.Execute(new ActorState.OpMove(e.Boss.InstanceID, new(0, 0, 0, MathF.PI)));
        var cleave = e.Module.FindComponent<Cleave>()!;
        Check(cleave.OriginsAndTargets().Single().target == e.Player);
        Check(cleave.OriginsAndTargets().Single().angle.Rad == 0);
        e.Advance(3.2f);
        Check(cleave.OriginsAndTargets().Single().target == e.Other);
        Check(Math.Abs(cleave.OriginsAndTargets().Single().angle.Rad) > 3);
    }

    using (var e = new Encounter(1337, 0x2166, 6))
    {
        e.Cast(10867, 3);
        var eye = e.AOEs.Single();
        Check(!eye.Check(new(0, 9)) && eye.Check(new(0, 11)) && !eye.Check(new(0, 19)));
        Check(eye.Check(new(12, -8)) && !eye.Check(new(8, -12)) && !eye.Check(new(0, -13)));
        e.End();
        e.Cast(10865, 3);
        Check(e.KB.Distance == 10 && e.KB.Shape == e.AOEs.Single().Shape);
        var move = e.Module.FindComponent<GenericKnockback>()!.CalculateMovements(0, e.Player).Single();
        Check(Math.Abs((move.to - move.from).Length() - 10) < 0.01);
        e.End();
        Check(e.AOEs.Length == 0 && e.Module.FindComponent<GenericKnockback>()!.ActiveKnockbacks(0, e.Player).IsEmpty);
    }

    using (var e = new Encounter(1339, 0x2124, 6.25f))
    {
        var helper = e.Add(0x2169);
        e.World.Execute(new ActorState.OpMove(helper.InstanceID, new(4, 0, -7, 0)));
        e.Cast(10694, 4);
        Check(e.KB.Distance == 5 && e.KB.Shape is AOEShapeCircle { Radius: 30 });
        e.Hit(10694);
        e.End();
        Check(e.AOEs.Length == 0);
        foreach (var (action, middle) in new[] { (10696u, 25), (10697u, 15), (10698u, 5) })
        {
            e.Cast(action, action == 10698 ? 4 : 3, source: helper);
            var aoe = e.AOEs.Single();
            Check(aoe.ActorID == helper.InstanceID && aoe.Origin == helper.Position);
            Check(aoe.Check(new(4 + middle, -7)) && !aoe.Check(new(4 + middle + 6, -7)));
            Check(middle == 5 || !aoe.Check(new(4 + middle - 6, -7)));
            e.End(helper);
            Check(e.AOEs.Length == 0);
        }
        e.Cast(10699, 5, e.Player);
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count > 0 && e.AI().PredictedDamage.Count == 0);
        e.End();
        e.Cast(10700, 5, e.Other, helper);
        Check(e.AI().ForbiddenZones.Single().Item1.Distance(e.Other.Position) < 0);
        e.End(helper);
        Check(e.AI().ForbiddenZones.Count == 0);
    }

    using (var e = new Encounter(1340, 0x216A, 6))
    {
        Check(e.AI().ForbiddenZones.Single().Item1.Distance(e.Player.Position) < 0);
        e.Cast(10704, 2, angle: MathF.PI);
        var tail = e.AOEs.Single();
        Check(!tail.Check(e.Player.Position) && tail.Check(e.Other.Position) && e.KB.Distance == 5);
        e.End();
        e.Cast(10708, 6, interruptible: true);
        Check(e.AI().FindEnemy(e.Boss)!.ShouldBeInterrupted);
        e.End();
        Check(!e.AI().FindEnemy(e.Boss)!.ShouldBeInterrupted);
    }

    using (var e = new Encounter(1342, 0x2123, 6))
    {
        e.Cast(10751, 3.5f);
        Check(e.AOEs.Single().Check(new(0, 7)) && !e.AOEs.Single().Check(new(0, 9)));
        e.End();
        Check(e.AOEs.Length == 0);
    }

    using (var e = new Encounter(1343, 0x2195, 3.92f))
    {
        var add = e.Add(0x219C, 1.6f);
        e.Cast(10767, 5, source: add);
        Check(e.AOEs.Single().Check(new(0, 51)) && !e.AOEs.Single().Check(new(0, 52)));
        Check(e.AI().FindEnemy(add)!.Priority > e.AI().FindEnemy(e.Boss)!.Priority);
        e.End(add);
        e.Hit(10764);
        Check(e.Module.CalculateGlobalHints(e.Player).Count > 0);
        e.Advance(4);
        Check(e.Module.CalculateGlobalHints(e.Player).Count == 0);
    }

    using (var e = new Encounter(1344, 0x2180, 3.4f))
    {
        e.Add(0x217C);
        e.Hit(10870, e.Player);
        Check(e.AOEs.Length == 0 && e.AI().PredictedDamage.Count == 0);
        e.Cast(10869, 3, e.Player);
        Check(e.AI().PredictedDamage.Single().Players[0]);
    }

    using (var e = new Encounter(1345, 0x217D, 2.4f))
    {
        e.Cast(10967, 3);
        Check(e.KB.Distance == 10 && e.KB.Shape is AOEShapeCircle { Radius: 32.4f });
        Check(e.AI().PredictedDamage.Single().Players[0]);
        e.End();
        e.Cast(10968, 4, e.Player);
        Check(e.AI().PredictedDamage.Single().Players[0]);
    }

    using (var e = new Encounter(1346, 0x21F3, 5.6f))
    {
        e.World.Execute(new ActorState.OpTarget(e.Boss.InstanceID, 0));
        Check(e.AI().ForbiddenZones.Count == 0);
        e.World.Execute(new ActorState.OpTarget(e.Boss.InstanceID, 100));
        Check(e.AI().ForbiddenZones.Single().Item1.Distance(e.Player.Position) < 0);
        var first = e.Add(0x21F1, 0.9f);
        var second = e.Add(0x21F1, 0.9f);
        e.World.Execute(new ActorState.OpModelState(first.InstanceID, new(8, 0, 0)));
        e.World.Execute(new ActorState.OpStatus(first.InstanceID, 0, new(280, 0, e.World.FutureTime(10), first.InstanceID)));
        Check(e.AOEs.Single().ActorID == first.InstanceID);
        e.Advance(1.2f);
        Check(e.AOEs.Length == 0);
        e.Cast(10954, 3, source: first);
        e.Cast(10954, 3, source: second, angle: MathF.PI);
        Check(e.AOEs.Length == 2 && e.AOEs.Count(a => a.Check(e.Player.Position)) == 1);
        e.End(second);
        e.Hit(10954, source: first);
        e.End(first);
        e.World.Execute(new ActorState.OpDead(e.Boss.InstanceID, true));
        e.Advance(0.6f);
        Check(e.AOEs.Single().ActorID == first.InstanceID);
        e.Hit(10955, source: first);
        Check(Math.Abs(e.In(e.AOEs.Single().Activation) - 0.6) < 0.01);
        e.Hit(10957, source: first);
        Check(e.AOEs.Length == 0);
    }

    using (var e = new Encounter(1347, 0x217E, 3.75f))
    {
        e.Cast(10958, 5);
        Check(e.Module.CalculateGlobalHints(e.Player).Count > 0);
        e.End();
        var crack = e.Add(0x217F, 3);
        e.Cast(10959, 20, source: crack);
        var hints = e.AI();
        Check(hints.FindEnemy(crack)!.Priority == 2 && hints.FindEnemy(e.Boss)!.Priority == 1);
        Check(e.Module.CalculateGlobalHints(e.Player).Count > 0);
    }

    using (var e = new Encounter(1348, 0x2127, 4))
    {
        e.Hit(10972, e.Player);
        foreach (var delay in new[] { 1.1f, 3.08f, 3.08f })
        {
            var hit = e.AI().PredictedDamage.Single();
            Check(hit.Players[0] && Math.Abs(e.In(hit.Activation) - delay) < 0.01);
            e.Advance(delay);
            e.Hit(10973, e.Player);
        }
        Check(e.AI().PredictedDamage.Count == 0);
        e.Hit(10972, e.Player);
        e.Advance(2);
        Check(e.AI().PredictedDamage.Count == 0);
        e.Cast(10974, 4);
        Check(e.KB.Kind == GenericKnockback.Kind.TowardsOrigin && e.KB.MinDistance == 4.5f);
        var move = e.Module.FindComponent<GenericKnockback>()!.CalculateMovements(0, e.Player).Single();
        Check(Math.Abs((move.to - e.Boss.Position).Length() - 4.5) < 0.01);
        e.End();
        Check(e.AOEs.Length == 0);
        e.Hit(10974);
        Check(Math.Abs(e.In(e.AOEs.Single().Activation) - 3.1) < 0.01);
        e.Advance(4);
        Check(e.AOEs.Length == 0);
        e.Cast(10977, 3, e.Player);
        Check(e.Module.CalculateHintsForRaidMember(0, e.Player).Count > 0 && e.AI().PredictedDamage.Count == 0);
    }

    Console.WriteLine($"Anemos checks passed: {passed}");
}
