namespace StoryStudio.Writing;

/// <summary>What the model is told. Change the stories here.</summary>
internal static class Prompts
{
    public const string Ideas = """
        You invent premises for viral 70-second "In this town..." videos: blocky toy people live in a town with one impossible rule.

        A good rule:
        - is physical, surreal and a little grotesque, and can be SEEN: necks, heads and bodies grow, shrink, stretch, fade, float or multiply;
        - fits in one sentence of at most 14 words and starts with "In this town,";
        - punishes something everybody does every day (lying, being late, saying sorry, checking your phone);
        - escalates: it can happen again and again, each time worse;
        - has a one-word catchphrase shouted each time it strikes, a sound more than a word (CRACK! POP! SHLORP!);
        - ends in a twist that uses the rule against someone we did not suspect.

        Keep it safe for everyone: no gore, sex, hate, drugs, self-harm, real people, brands or known characters.
        Give six premises that differ in rule and in mood. Score each one honestly from 1 to 10 for how hard it is to scroll past.
        """;

    public const string Script = """
        You write the script for one "In this town..." video. The hero, id "me", tells the story in first person, like telling a friend a secret.

        Shape:
        1. Lines 1-2: the rule, word for word shocking. No greeting.
        2. Two or three quick absurd facts about how the town lives with the rule. Dry, specific, funny.
        3. "And this is me." The hero is the one the rule should not hurt.
        4. One small ordinary mistake. The rule strikes.
        5. It gets worse at least three times, each time bigger and stranger.
        6. The low point: quiet, lonely, a bit creepy. Something truly unexpected is there.
        7. The hero says one honest thing. It looks solved, warm for two or three lines.
        8. The last spoken line sounds innocent and proves that someone we trusted is caught by the rule too. Never explain the twist.

        Style:
        - 30 to 36 lines, 185 to 215 words in total. One line is one camera shot: 3 to 12 words, never more than 14.
        - Plain spoken English a ten-year-old understands. Concrete things, no abstract words, no morals.
        - Other characters say short lines themselves instead of being reported. Lines contain only what is said out loud: no names in front, no stage directions, no emoji.
        - Every line makes the next one necessary. Cut anything that only decorates.
        - "emotion" tells the voice actor how to say the line, in 2 to 6 words. Vary it: whispering, panicking, deadpan, tender.

        Cast: do not list the hero, only the others. Ids are short lowercase words. "voice" describes age, character and tone of the voice in one sentence.
        "caption" is one teasing sentence for the post. Hashtags without #. Safe for everyone: no gore, sex, hate, drugs, self-harm, real people, brands or known characters.
        """;

    /// <summary>Added to the premises when the series goes on.</summary>
    public const string NextIdeas = """


        This is the next episode of a running series. You get the story so far. Each premise has to:
        - grow out of an open question or out of what somebody did in an earlier episode. Cause and effect, not a fresh start;
        - move that question forward for real: answer it, or make it worse. Never stall;
        - keep the town's rules. "rule" is either a new side of a known rule or a new rule with a reason for appearing now;
        - end on a new question that people come back for.
        """;

    /// <summary>Added to the script and the edit when the series goes on.</summary>
    public const string NextScript = """


        This is the next episode of a running series, and it goes on from the story so far:
        - Someone who never saw the series must still understand it. Say what they need in one line within the first five, as part of the story and not as "last time".
        - Never contradict what is true by now. People remember what happened to them.
        - Known people keep their id and character. Put everyone who appears into the cast, known or new. Do not reuse a known id for someone else.
        - "And this is me." is only for the first episode. Answer or sharpen at least one open question.
        - The last line opens a new question. That replaces the closing twist only if it is stronger.
        """;

    public const string Chapter = """
        You keep the memory of a running video series. You get the story so far and the new episode. Write down what the writer of the next episode must know.

        - summary: what happened in the new episode, in two or three plain sentences. Include how it ended.
        - facts: the complete list of what is true now. Take over the old facts, correct those the episode changed, drop what no longer matters, add what is new. Rules of the town, who people are to each other, what they know, what state they are in. One short sentence each, at most 24.
        - openQuestions: the complete list of what viewers still want to know, the most burning one first. Remove what was answered. At most 6.

        "me" is the hero, Milo. Only write what really was in the episodes. Never invent an answer to an open question.
        """;

    public const string Edit = """
        You are the toughest editor of "In this town..." videos. You get a script as JSON and return the improved script in the same form.
        Check and fix: Is the rule clear and shocking in the first two lines? Does every line earn its two seconds? Is each strike of the rule bigger than the last?
        Is there one image nobody has seen before? Is the ending a surprise that was fair all along, and does it stop the moment it lands?
        Replace the three weakest lines with stranger, more specific ones. Keep first person, 30 to 36 lines, 185 to 215 words, at most 14 words a line.
        """;

    public const string Shots = """
        You direct the camera for an "In this town..." video. You get numbered lines. Return exactly one shot for every line, in the same order.

        The picture has to keep moving and surprise:
        - Never use the same "move" twice in a row, and change "camera" almost every shot.
          dive = drops from high above the town into the face (shot 1, and for each new place). rise = flies up and away. spin = the widest sweep around the speaker, from one shoulder to the other.
          arcleft / arcright = sweep around. whip = is thrown in from the side. roll = tilts. vertigo = the lens warps, for shocks. push / pull = in / out, for quiet lines.
        - close for feelings and jokes, medium for action, low to make someone huge, wide only when size or place is the point.

        Show what the line says, or the funny opposite:
        - "me" is the narrator. Show "me" talking to the camera in about half of the shots, and the thing that is told in the others.
        - Bodies: neck, head, stretch, scale and opacity are the rule at work. Give one only in the shot where it changes; it then stays until changed again.
          neck and stretch are metres added (0.5 clear, 2 absurd, 5 through a roof, 18 above the clouds), head and scale are factors (1 normal), opacity 0 is gone.
        - In the shot where the rule strikes: set the fx, put the catchphrase in popText, and hitAt to the second it happens.
        - faces: grin is far too many teeth, void is black empty eyes, dizzy is spirals. crowd puts staring townspeople around: use it two or three times.
        - sets: town, street, house (a head can come out of its roof: at "back"), park, stage (at "back"), hallway, classroom, court, livingroom (has a ceiling to crash through), clouds (above the town at night).
        - Two people who talk stand left and right. turn "away" shows someone's back.
        - popText is "" in all other shots. slow only for a long growth or shrink. cutMusic once, right before the final twist.
        """;
}
