using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class BattleCastTests
{
    private const int FirstPlayerId = 1;
    private const int SecondPlayerId = 2;

    [TestMethod]
    public void CastRegistersTheFirstTurnOfThePlayerWhoStarts()
    {
        var battle = NewBattle();
        var skill = new Skill { Id = 10 };

        var turn = battle.Cast(FirstPlayerId, skill.Id, [skill], []);

        Assert.AreEqual(1, turn.Number);
        Assert.AreEqual(FirstPlayerId, turn.Player.Id);
        Assert.AreSame(skill, turn.Skill);
        Assert.HasCount(1, battle.Turns);
    }

    [TestMethod]
    public void CastRecordsWhenTheTurnWasCast()
    {
        var battle = NewBattle();
        var skill = new Skill { Id = 10 };
        var before = DateTime.UtcNow;

        var turn = battle.Cast(FirstPlayerId, skill.Id, [skill], []);

        Assert.IsTrue(turn.CastAt >= before && turn.CastAt <= DateTime.UtcNow);
    }

    [TestMethod]
    public void TurnPassesToTheRivalAfterCasting()
    {
        var battle = NewBattle();
        var skill = new Skill { Id = 10 };

        battle.Cast(FirstPlayerId, skill.Id, [skill], []);
        var turn = battle.Cast(SecondPlayerId, skill.Id, [skill], []);

        Assert.AreEqual(2, turn.Number);
        Assert.AreEqual(SecondPlayerId, turn.Player.Id);
        Assert.AreEqual(FirstPlayerId, battle.CurrentParticipant.Registration.Player.Id);
    }

    [TestMethod]
    public void CastingOutOfTurnThrows()
    {
        var battle = NewBattle();
        var skill = new Skill { Id = 10 };

        Assert.ThrowsExactly<NotYourTurnException>(() => battle.Cast(SecondPlayerId, skill.Id, [skill], []));
        Assert.IsEmpty(battle.Turns);
    }

    [TestMethod]
    public void PlayerOutsideTheBattleCannotCast()
    {
        var battle = NewBattle();
        var skill = new Skill { Id = 10 };

        Assert.ThrowsExactly<NotBattleParticipantException>(() => battle.Cast(3, skill.Id, [skill], []));
    }

    [TestMethod]
    public void SkillOutsideTheRepertoireCannotBeCast()
    {
        var battle = NewBattle();

        Assert.ThrowsExactly<SkillNotInRepertoireException>(
            () => battle.Cast(FirstPlayerId, 99, [new Skill { Id = 10 }], []));
        Assert.IsEmpty(battle.Turns);
    }

    [TestMethod]
    public void PlayerCannotRepeatTheirOwnSkill()
    {
        var battle = NewBattle();
        var skill = new Skill { Id = 10 };
        battle.Cast(FirstPlayerId, skill.Id, [skill], []);
        battle.Cast(SecondPlayerId, skill.Id, [skill], []);

        Assert.ThrowsExactly<SkillAlreadyUsedInBattleException>(
            () => battle.Cast(FirstPlayerId, skill.Id, [skill], []));
        Assert.HasCount(2, battle.Turns);
    }

    [TestMethod]
    public void EighthCastMovesTheBattleToArbitration()
    {
        var battle = NewBattle();
        List<Skill> repertoire = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }, new() { Id = 4 }];

        foreach (var skill in repertoire)
        {
            battle.Cast(FirstPlayerId, skill.Id, repertoire, []);
            Assert.AreEqual(BattleStatus.Pending, battle.Status);
            battle.Cast(SecondPlayerId, skill.Id, repertoire, []);
        }

        Assert.AreEqual(BattleStatus.InArbitration, battle.Status);
        Assert.HasCount(8, battle.Turns);
    }

    [TestMethod]
    public void NinthCastIsRejectedBecauseTheBattleIsNotPending()
    {
        var battle = NewBattle();
        List<Skill> repertoire = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }, new() { Id = 4 }, new() { Id = 5 }];
        foreach (var skill in repertoire.Take(4))
        {
            battle.Cast(FirstPlayerId, skill.Id, repertoire, []);
            battle.Cast(SecondPlayerId, skill.Id, repertoire, []);
        }

        Assert.ThrowsExactly<BattleNotPendingException>(() => battle.Cast(FirstPlayerId, 5, repertoire, []));
        Assert.HasCount(8, battle.Turns);
    }

    [TestMethod]
    public void OnlyMandatorySkillsCanBeCastWhenPendingOnesEqualRemainingTurns()
    {
        var battle = NewBattle();
        List<Skill> repertoire = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }, new() { Id = 4 }, new() { Id = 5 }];
        List<int> mandatorySkillIds = [1, 2];
        foreach (var skillId in new[] { 3, 4 })
        {
            battle.Cast(FirstPlayerId, skillId, repertoire, mandatorySkillIds);
            battle.Cast(SecondPlayerId, skillId, repertoire, mandatorySkillIds);
        }

        Assert.ThrowsExactly<MandatorySkillRequiredException>(
            () => battle.Cast(FirstPlayerId, 5, repertoire, mandatorySkillIds));
        Assert.HasCount(4, battle.Turns);
    }

    [TestMethod]
    public void PendingMandatorySkillIsAcceptedWhenItIsForced()
    {
        var battle = NewBattle();
        List<Skill> repertoire = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }];
        List<int> mandatorySkillIds = [1, 2];
        battle.Cast(FirstPlayerId, 3, repertoire, mandatorySkillIds);
        battle.Cast(SecondPlayerId, 3, repertoire, mandatorySkillIds);
        battle.Cast(FirstPlayerId, 1, repertoire, mandatorySkillIds);
        battle.Cast(SecondPlayerId, 1, repertoire, mandatorySkillIds);

        var turn = battle.Cast(FirstPlayerId, 2, repertoire, mandatorySkillIds);

        Assert.AreEqual(5, turn.Number);
        Assert.AreEqual(2, turn.Skill.Id);
    }

    private static Battle NewBattle() =>
        new(BattleTests.RegistrationFor(FirstPlayerId), BattleTests.RegistrationFor(SecondPlayerId), firstPlaysFirst: true);
}