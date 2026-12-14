using Werkwoorden.Domain.Common;
using Werkwoorden.Domain.Progress;
using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Domain.Exercises;

/// <summary>Sides of a verb card, in the order learners recite them: lopen – liep – gelopen.</summary>
public enum CardSide
{
    Picture = 0,
    Infinitive = 1,
    Imperfectum = 2,
    Perfectum = 3,
    Plusquamperfectum = 4,
}

public enum SelfCheck
{
    Knew,
    DidNotKnow,
}

/// <summary>One card: a verb, the side it shows and the learner's own answer.</summary>
public sealed class Flashcard(Verb verb)
{
    public const int SideCount = 5;

    public Verb Verb { get; } = verb;

    public CardSide Side { get; private set; } = CardSide.Picture;

    public SelfCheck? Result { get; private set; }

    /// <summary>All forms have been shown: "Knew" / "Didn't know" can be answered.</summary>
    public bool IsLastSide => Side == CardSide.Plusquamperfectum;

    /// <summary>Tap, Enter or Space: the next side, after the last one back to the picture.</summary>
    public void Flip() => Side = (CardSide)(((int)Side + 1) % SideCount);

    public void Show(CardSide side) => Side = side;

    public void Mark(SelfCheck result)
    {
        Result = result;
        Side = CardSide.Picture;
    }

    public void Reset()
    {
        Result = null;
        Side = CardSide.Picture;
    }
}

/// <summary>The cards on the Kaarten page.</summary>
public sealed class FlashcardDeck
{
    private List<Flashcard> _cards;

    public FlashcardDeck(IEnumerable<Verb> verbs)
        : this(verbs.Select(v => new Flashcard(v)))
    {
    }

    public FlashcardDeck(IEnumerable<Flashcard> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);
        _cards = cards.ToList();
    }

    public IReadOnlyList<Flashcard> Cards => _cards;

    /// <summary>The side all cards show, or null when they differ.</summary>
    public CardSide? CommonSide =>
        _cards.Count > 0 && _cards.All(c => c.Side == _cards[0].Side) ? _cards[0].Side : null;

    public int Knew => _cards.Count(c => c.Result == SelfCheck.Knew);

    public int DidNotKnow => _cards.Count(c => c.Result == SelfCheck.DidNotKnow);

    public bool IsFinished => _cards.Count > 0 && _cards.All(c => c.Result is not null);

    /// <summary>Turns every card to the same side, to learn one form for all verbs at once.</summary>
    public void ShowAll(CardSide side)
    {
        foreach (var card in _cards)
        {
            card.Show(side);
        }
    }

    public void Shuffle(Random random) => _cards = _cards.Shuffled(random);

    public void Restart()
    {
        foreach (var card in _cards)
        {
            card.Reset();
        }
    }
}

/// <summary>Kaarten: one card per verb of the set, in the set's order.</summary>
public sealed class KaartenGenerator : IExerciseGenerator<Flashcard>
{
    public string Mode => Modes.Kaarten;

    public IReadOnlyList<Flashcard> Generate(ExerciseContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Verbs.Select(v => new Flashcard(v)).ToList();
    }
}
