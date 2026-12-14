using Werkwoorden.Domain.Exercises;

namespace Werkwoorden.Tests.Domain;

public class FlashcardTests
{
    [Fact]
    public void Flip_goes_through_all_sides_and_back_to_the_picture()
    {
        var card = new Flashcard(TestVerbs.Lopen);
        var seen = new List<CardSide> { card.Side };

        for (var i = 0; i < Flashcard.SideCount; i++)
        {
            card.Flip();
            seen.Add(card.Side);
        }

        Assert.Equal(
            [CardSide.Picture, CardSide.Infinitive, CardSide.Imperfectum, CardSide.Perfectum, CardSide.Plusquamperfectum, CardSide.Picture],
            seen);
    }
}
