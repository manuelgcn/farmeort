using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class TournamentTests
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    [TestMethod]
    public void ValidNameIsStored()
    {
        var tournament = new Tournament { Name = "Torneo de primavera" };

        Assert.AreEqual("Torneo de primavera", tournament.Name);
    }

    [TestMethod]
    public void EmptyNameThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Name = "" });
    }

    [TestMethod]
    public void NullNameThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Name = null! });
    }

    [TestMethod]
    public void WhitespaceNameThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Name = "      " });
    }

    [TestMethod]
    public void NameShorterThanFiveCharsAfterTrimmingThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Name = "   Ab   " });
    }

    [TestMethod]
    public void NameIsStoredWithoutSurroundingSpaces()
    {
        var tournament = new Tournament { Name = "  Torneo de primavera  " };

        Assert.AreEqual("Torneo de primavera", tournament.Name);
    }

    [TestMethod]
    public void NameShorterThanFiveCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Name = "Torn" });
    }

    [TestMethod]
    public void NameLongerThanSixtyCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Name = new string('a', 61) });
    }

    [TestMethod]
    public void ValidCodeIsStored()
    {
        var tournament = new Tournament { Code = "F467B3TH4" };

        Assert.AreEqual("F467B3TH4", tournament.Code);
    }

    [TestMethod]
    public void EmptyCodeThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Code = "" });
    }

    [TestMethod]
    public void CodeIsStoredWithoutSurroundingSpaces()
    {
        var tournament = new Tournament { Code = "  F467B3TH4  " };

        Assert.AreEqual("F467B3TH4", tournament.Code);
    }

    [TestMethod]
    public void CodeShorterThanFiveCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Code = "F67" });
    }

    [TestMethod]
    public void CodeLongerThanTwentyCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Code = new string('A', 21) });
    }

    [TestMethod]
    public void CodeWithNonAlphanumericCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Code = "F4@67B3TH4" });
    }

    [TestMethod]
    public void CodeWithInnerSpaceThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Code = "F4 67B3TH4" });
    }

    [TestMethod]
    public void DescriptionIsStoredWithoutSurroundingSpaces()
    {
        var tournament = new Tournament { Description = "  Torneo abierto a todos los jugadores  " };

        Assert.AreEqual("Torneo abierto a todos los jugadores", tournament.Description);
    }

    [TestMethod]
    public void NullDescriptionThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Description = null! });
    }

    [TestMethod]
    public void DescriptionLongerThanFiveHundredCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Description = new string('a', 501) });
    }

    [TestMethod]
    public void DescriptionShorterThanTwentyCharsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Description = new string('a', 19) });
    }

    [TestMethod]
    public void EndDateNotAfterStartDateThrows()
    {
        var startDate = Today.AddDays(10);

        Assert.ThrowsExactly<ValidationException>(() => new Tournament().SetDates(startDate, startDate));
    }

    [TestMethod]
    public void DatesStartingTodayAreStored()
    {
        var tournament = new Tournament();
        var endDate = Today.AddDays(3);

        tournament.SetDates(Today, endDate);

        Assert.AreEqual(Today, tournament.StartDate);
        Assert.AreEqual(endDate, tournament.EndDate);
    }

    [TestMethod]
    public void PastStartDateThrowsWhenCheckingCreationRule()
    {
        var tournament = new Tournament();
        tournament.SetDates(Today.AddDays(-1), Today.AddDays(5));

        Assert.ThrowsExactly<ValidationException>(() => tournament.EnsureStartDateIsNotPast());
    }

    [TestMethod]
    public void OpenTournamentCanBeModified()
    {
        new Tournament().EnsureIsOpen();
    }

    [TestMethod]
    public void TournamentInProgressCannotBeModified()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };

        Assert.ThrowsExactly<TournamentNotOpenException>(tournament.EnsureIsOpen);
    }

    [TestMethod]
    public void CancellingOpenTournamentMarksItCancelled()
    {
        var tournament = new Tournament();

        tournament.Cancel();

        Assert.AreEqual(TournamentStatus.Cancelled, tournament.Status);
    }

    [TestMethod]
    public void CancellingTournamentCancelsItsRegistrations()
    {
        var tournament = new Tournament();
        tournament.Registrations.Add(AcceptedRegistration());
        tournament.Registrations.Add(AcceptedRegistration());

        tournament.Cancel();

        Assert.IsTrue(tournament.Registrations.All(registration => registration.Status == RegistrationStatus.Cancelled));
    }

    [TestMethod]
    public void TournamentInProgressCanBeCancelled()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };

        tournament.Cancel();

        Assert.AreEqual(TournamentStatus.Cancelled, tournament.Status);
    }

    [TestMethod]
    public void CancelledTournamentCannotBeCancelledAgain()
    {
        var tournament = new Tournament { Status = TournamentStatus.Cancelled };

        Assert.ThrowsExactly<TournamentCannotBeCancelledException>(tournament.Cancel);
    }

    [TestMethod]
    public void FinishedTournamentCannotBeCancelled()
    {
        var tournament = new Tournament { Status = TournamentStatus.Finished };

        Assert.ThrowsExactly<TournamentCannotBeCancelledException>(tournament.Cancel);
    }

    [TestMethod]
    public void PowerOfTwoCapacityIsStored()
    {
        var tournament = new Tournament { Capacity = 8 };

        Assert.AreEqual(8, tournament.Capacity);
    }

    [TestMethod]
    public void CapacityBelowFourThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Capacity = 2 });
    }

    [TestMethod]
    public void CapacityAboveSixtyFourThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Capacity = 128 });
    }

    [TestMethod]
    public void OddCapacityThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Capacity = 5 });
    }

    [TestMethod]
    public void CapacityBelowAcceptedRegistrationsThrows()
    {
        var tournament = new Tournament { Capacity = 8 };
        for (var i = 0; i < 5; i++)
        {
            tournament.Registrations.Add(AcceptedRegistration());
        }

        Assert.ThrowsExactly<TournamentCapacityBelowRegistrationsException>(() => tournament.Capacity = 4);
    }

    [TestMethod]
    public void CancelledRegistrationsDoNotCountAgainstCapacity()
    {
        var tournament = new Tournament { Capacity = 8 };
        for (var i = 0; i < 5; i++)
        {
            tournament.Registrations.Add(AcceptedRegistration());
        }

        tournament.Registrations[0].Cancel();
        tournament.Capacity = 4;

        Assert.AreEqual(4, tournament.Capacity);
    }

    [TestMethod]
    public void EvenCapacityThatIsNotPowerOfTwoThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { Capacity = 6 });
    }

    [TestMethod]
    public void NewTournamentHasNoRequiredSkills()
    {
        Assert.IsEmpty(new Tournament().RequiredSkillIds);
    }

    [TestMethod]
    public void NewTournamentHasNoRegistrations()
    {
        Assert.IsEmpty(new Tournament().Registrations);
    }

    [TestMethod]
    public void NullRequiredSkillsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { RequiredSkillIds = null! });
    }

    [TestMethod]
    public void TwoRequiredSkillsAreStored()
    {
        var tournament = new Tournament { RequiredSkillIds = [1, 3] };

        CollectionAssert.AreEqual(new List<int> { 1, 3 }, tournament.RequiredSkillIds);
    }

    [TestMethod]
    public void NoRequiredSkillsAreAccepted()
    {
        var tournament = new Tournament { RequiredSkillIds = [] };

        Assert.IsEmpty(tournament.RequiredSkillIds);
    }

    [TestMethod]
    public void MoreThanTwoRequiredSkillsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { RequiredSkillIds = [1, 3, 5] });
    }

    [TestMethod]
    public void RepeatedRequiredSkillThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Tournament { RequiredSkillIds = [3, 3] });
    }

    private static Registration AcceptedRegistration() =>
        new(new User("Pedro", "Perez", "pepe@farmeort.uy", "pepe", "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player));
}