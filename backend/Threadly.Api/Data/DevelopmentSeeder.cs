using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Threadly.Api.Models;

namespace Threadly.Api.Data;

public static class DevelopmentSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        // Migrations are an explicit setup step; seeding never changes the schema.
        if (await db.Database.GetPendingMigrationsAsync() is var pending && pending.Any())
            throw new InvalidOperationException("Apply EF migrations before starting: dotnet ef database update --project backend/Threadly.Api");

        string[] names = ["oliver_chen", "maya_designs", "alex_morgan", "sophia_reads", "nora_codes", "sam_rivera"];
        var authors = new List<ApplicationUser>();
        foreach (var name in names)
        {
            var user = await users.FindByNameAsync(name);
            if (user is null)
            {
                user = new ApplicationUser { Id = Guid.NewGuid(), UserName = name, Email = $"{name}@example.test", CreatedAt = DateTime.UtcNow.AddDays(-42 - authors.Count * 11) };
                var result = await users.CreateAsync(user, "ThreadlyDemo2026!");
                if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
            }
            authors.Add(user);
        }

        (string Title, string Content)[] samples = [
            ("The internet feels smaller when you find your people.", "I used to think the best thing about the internet was having access to everything. Lately, I think it’s finding a few people who care about the same oddly specific things you do.\n\nA thoughtful post, a shared perspective, a small idea that stays with you all day. Those little moments make a big place feel a little more human.\n\nHere’s to more of those moments. What’s something you’ve been thinking about lately?"),
            ("A small reminder: you’re allowed to be a beginner.", "Started learning pottery last month. My first bowl looks like it’s been through a minor natural disaster, and honestly? I love it.\n\nThere’s something freeing about doing something you’re not good at, simply because you enjoy it. No portfolio, no side hustle, no pressure to turn it into anything.\n\nMake the wonky bowl. Write the messy first draft. Start somewhere."),
            ("What building my first side project actually taught me", "It wasn’t the framework. It wasn’t the perfect folder structure. It was learning to make something small, finish it, and put it in front of another person.\n\nI spent two weeks choosing a stack and one weekend building the actual idea. Next time I’m reversing that ratio.\n\nMy new rule: if I can’t describe the first version in one sentence, it’s probably too big."),
            ("I traded my morning scroll for twenty pages", "Nothing dramatic. Just a book where my phone used to be, and twenty pages before the day begins.\n\nThree weeks in, mornings feel a little quieter. I’m currently reading A Psalm for the Wild-Built and taking my time with it.\n\nIf you’ve found a small habit that makes your day better, I’d love to read about it in a post of your own."),
            ("Good design is often just knowing what to leave out", "I removed half the elements from a dashboard I’ve been working on. Somehow it became twice as useful.\n\nEvery button asks for attention. Every label asks to be read. Being intentional about what earns that space is probably the most valuable skill I’m learning."),
            ("The best part of a walk is having nowhere to be", "Took the long way home today. Found a tiny bookshop, a very opinionated cat, and the best patch of afternoon light.\n\nA reminder to myself that not every hour needs an output. Sometimes getting a little lost is the whole point."),
            ("A love letter to the humble README", "A good README is hospitality for developers. It says: here’s what this is, here’s how to make it work, and here’s where you can help.\n\nSpent an afternoon improving ours and our newest teammate was up and running in fifteen minutes. That felt better than shipping another feature."),
            ("Making room for a little creative boredom", "I’ve started leaving my headphones at home for short errands. The first few minutes feel strange, then my brain starts making its own entertainment.\n\nSome of my favorite ideas this month arrived somewhere between the grocery store and my front door."),
            ("The tiny joy of making something with friends", "Our group project finally runs on everyone’s machine. There were celebrations. There may have been cake.\n\nLearning to explain your decisions, ask for help early, and leave the code a little clearer for the next person is a project of its own."),
            ("You don’t need a perfect desk to do meaningful work", "My favorite thing I made this year started at the kitchen table, between a cold coffee and a pile of laundry.\n\nA nice workspace helps. A little curiosity, a bit of time, and the willingness to begin help more.")
        ];
        var authorIds = authors.Select(a => a.Id).ToArray();
        if (!await db.Posts.AnyAsync(p => p.CommunityId == null && authorIds.Contains(p.AuthorId)))
        {
            for (var i = 0; i < samples.Length; i++)
            {
                var (title, content) = samples[i];
                // Keep the original ten posts attached to their original four authors.
                var author = authors[i % 4];
                db.Posts.Add(new Post { Id = DemoId(10 + i), Title = title, Content = content, AuthorId = author.Id, CreatedAt = DateTime.UtcNow.AddHours(-2 - i * 5) });
            }
        }
        await db.SaveChangesAsync();
        await SeedDiscussionsAsync(db, authors);
    }

    private static async Task SeedDiscussionsAsync(ApplicationDbContext db, List<ApplicationUser> authors)
    {
        var now = DateTime.UtcNow;
        DemoCommunity[] samples = [
            new("Build Together", "Side projects, small wins, and honest lessons from making things. Share what you are building and help someone take the next step.", 0, [0, 1, 2, 4], [
                ("What are you building this weekend?", "I am making a tiny reading tracker: a title, a few notes, and a list of books I want to come back to. No recommendations engine, just somewhere to remember the good bits.\n\nWhat is on your workbench? Half-finished experiments count too."),
                ("The smallest feature that made our project feel real", "We added a useful empty state and a clear way to recover from an error. It took less than an afternoon, but suddenly our little app felt much easier to use.\n\nWhich small change made the biggest difference in your project?"),
                ("Can I share my project here?", "I have been building a little habit journal and would love feedback on the first screen. It is a personal weekend project.\n\nIs a separate post the best place for feedback, or should we keep project links in the weekly showcase?"),
                ("A checklist for handing your project to a teammate", "Can they run it from the README? Are the example settings complete? Does the first page contain something useful?\n\nWe tried our setup on a fresh machine and found three assumptions we had forgotten to write down."),
                ("What did you deliberately leave out of version one?", "I removed notifications, custom themes, and five settings that nobody had asked for. The core flow is easier to explain now.\n\nI am collecting good examples of a smaller first release."),
                ("A good error message is part of the feature", "We replaced a generic failure message with a short explanation and a retry button. Our testers stopped wondering whether they had lost their work.\n\nWhat is the most helpful error message you have seen?"),
                ("Weekly small wins: something you finally finished", "My little project now runs on my friend's laptop without a call to explain the setup. That feels like a milestone.\n\nShare a small win from your week, technical or otherwise.")]),
            new("Design Details", "Thoughtful interfaces, accessible design, and the little decisions that make everyday software feel better.", 1, [1, 0, 3, 4], [
                ("One clear action beats five competing buttons", "I simplified a form to one primary action and moved the optional choices below it. People finished the task faster in our next round of feedback.\n\nHow do you decide what deserves the strongest visual emphasis?"),
                ("What makes a useful empty state?", "My favorite empty states explain what belongs on the page and give you a clear first step. A nice illustration helps, but the words do most of the work.\n\nShare an example that helped you get started."),
                ("Testing your interface without a mouse", "I spent twenty minutes using only Tab, Shift-Tab, Enter, and Escape. Found two missing focus styles and a dialog that was harder to close than it should have been.\n\nA small habit I am keeping."),
                ("A spacing system I can actually remember", "I am trying a small set of spacing values instead of adjusting every gap by eye. The page feels calmer, and I spend less time nudging things around.\n\nDo you have a simple rule that helps you stay consistent?")]),
            new("Book Corner", "A friendly place for current reads, thoughtful recommendations, and the passages that stay with you. Keep plot spoilers clearly marked.", 3, [3, 0, 2, 5], [
                ("What are you reading right now?", "I have two books on the go: a quiet novel for the evenings and a collection of essays for the train. Reading slowly has been a pleasant change.\n\nTell us your current read in a sentence, without spoilers."),
                ("The library hold that arrived at exactly the right time", "A book I reserved weeks ago arrived on a rainy Friday. I had forgotten why I picked it, which made opening it feel like a small surprise.\n\nDo you choose your next read carefully or follow whatever turns up?"),
                ("How do you remember what you read?", "I write down one sentence after finishing a chapter: something I noticed, a question, or a detail I want to remember. It is less intimidating than keeping a proper reading journal.\n\nWhat works for you?"),
                ("A short book can leave a long impression", "I finished a novella over a weekend and have been thinking about it all week. Sometimes a small story gives you just enough room to fill in the rest.\n\nWhat short read would you recommend to a busy friend?")]),
            new("Everyday Life", "Small discoveries, everyday routines, and good conversations. A place to notice the ordinary things that make a day better.", 2, [2, 0, 1, 5], [
                ("What tiny habit made your week better?", "I started putting tomorrow's essentials by the door before bed. It sounds almost too simple, but mornings have been less frantic.\n\nWhat is one small thing you are glad you started doing?"),
                ("An afternoon with no plan", "I left a Saturday afternoon open and ended up cooking with a friend, taking a walk, and finding a new little cafe. Nothing remarkable, just a good day.\n\nI would like to leave more room for afternoons like that."),
                ("The repair that was easier than replacing it", "A loose chair leg turned out to need ten minutes and a little patience. I had been ignoring it for months.\n\nWhat did you fix recently that made you wonder why you waited so long?"),
                ("Your favorite low-effort way to unwind", "Mine is making tea and watering the plants before I look at another screen. A very ordinary ritual, but it draws a line between work and the rest of the evening.\n\nWhat helps you switch gears?")]),
            new("On the Trail", "Local walks, gentle adventures, and time outside. Trade practical tips, favorite routes, and stories from taking the long way home.", 5, [5, 1, 4], [
                ("The best walk is sometimes the one near home", "I tried a path ten minutes from my door that I had always hurried past. There was a quiet stretch of trees and a bench with a surprisingly good view.\n\nWhat have you discovered close to home?"),
                ("What is always in your day bag?", "Water, a light layer, a snack, and a small rubbish bag have earned permanent places in mine. I keep trying to bring less, but those four things always come along.\n\nWhat do you never leave behind?"),
                ("Learning to enjoy a slower pace", "We took a shorter route and stopped whenever something caught our eye. It was our least ambitious walk in weeks and one of my favorites.\n\nDistance is only one way to measure a good day outside."),
                ("A rainy walk that was worth it", "Good shoes, a waterproof layer, and the promise of soup afterward were enough to get me out the door. The park was almost empty and everything smelled fresh.\n\nAny tips for enjoying less-than-perfect weather?")]),
            new("The Test Kitchen", "Home cooking without the pressure. Share reliable recipes, happy experiments, and the lessons from dinner that did not quite go to plan.", 4, [4, 2, 3], [
                ("Your reliable meal for a busy evening", "Mine is rice, roasted vegetables, and whatever sauce is already in the fridge. Nothing fancy, but I can make it without much thought.\n\nWhat is the meal you return to when the day has been long?"),
                ("A recipe is a starting point", "I swapped two ingredients in a soup because that was what I had, and it turned into something I want to make again. I wrote down the changes before I forgot them.\n\nWhat accidental variation became a favorite?"),
                ("The small kitchen skill that helped the most", "Learning to taste and adjust as I cook has helped more than buying another gadget. A little salt or acid often makes the difference I was looking for.\n\nWhat simple skill would you teach a beginner?"),
                ("Weekend baking: looks optional, tastes essential", "My first loaf leaned dramatically to one side. It still made excellent toast.\n\nShare a kitchen experiment that was not picture-perfect but absolutely worth making.")])
        ];
        string[][] replies = [
            ["Getting the first version into someone's hands taught me more than another week of polishing.", "I like the small scope. It leaves room to finish something and learn from it.", "A short README and one clear next step have helped our group a lot."],
            ["The keyboard check is such a useful habit. Focus should be easy to see on every control.", "Clear labels and a little breathing room make a bigger difference than extra decoration.", "I tried this on a smaller screen too. That is usually where I notice the confusing bits."],
            ["I keep a small notebook for the lines and questions I want to come back to.", "I love recommendations that explain the mood of a book without giving the story away.", "A few pages with breakfast has been an easy way to make time for reading."],
            ["Small routines are easier to keep when they solve an annoyance you already notice.", "This sounds like the kind of ordinary good day I want more of.", "I tried something similar this week. Keeping it simple is what made it stick."],
            ["A familiar route at a different time of day can feel surprisingly new.", "Water, a spare layer, and a snack are my essentials too. The snack is usually the first to go.", "Leaving time to stop and look around is my favorite part of a walk."],
            ["Writing down the changes is the step I always forget. Future me would appreciate it.", "A dependable meal beats an elaborate plan on a busy evening.", "My best kitchen experiments have not been the prettiest ones either."]
        ];
        string[] weekendReplies = [
            "A small reading tracker sounds useful. I would start with a single list and a notes field.",
            "I am making a timer for my pottery practice. One button, a clear display, and no account needed.",
            "My weekend goal is finally documenting the setup for our group project.",
            "A recipe notebook that remembers the changes I made last time. Nothing more ambitious than that.",
            "I am learning how to make forms work well with a keyboard. It is a good little project on its own.",
            "A map of local walks I want to revisit. For now it is just a list with notes.",
            "I like the idea of keeping quotes alongside the book title. That is what I always forget.",
            "I am cleaning up an old project so a friend can run it without me explaining every step.",
            "Finished my first working draft this morning. It is small, but it works!",
            "Testing it on someone else's laptop is my next step. There is always one setting I miss.",
            "I am taking a break from adding features and fixing the confusing bits in the first screen.",
            "These small projects are my favorite. Please share how the weekend goes."
        ];

        var postIds = await db.Posts.Select(p => p.Id).ToHashSetAsync();
        var commentIds = await db.Comments.Select(c => c.Id).ToHashSetAsync();
        for (var c = 0; c < samples.Length; c++)
        {
            var sample = samples[c];
            var communityId = DemoId(100 + c);
            var community = await db.Communities.SingleOrDefaultAsync(item => item.Id == communityId);
            if (community is null)
            {
                // A user-created community with the same name must be left alone.
                if (await db.Communities.AnyAsync(item => item.NormalizedName == sample.Name.ToUpperInvariant())) continue;
                community = new Community
                {
                    Id = communityId,
                    Name = sample.Name,
                    NormalizedName = sample.Name.ToUpperInvariant(),
                    Description = sample.Description,
                    OwnerId = authors[sample.Owner].Id
                };
                db.Communities.Add(community);
            }
            foreach (var member in sample.Members)
            {
                var userId = authors[member].Id;
                if (!await db.CommunityMembers.AnyAsync(m => m.CommunityId == communityId && m.UserId == userId))
                    db.CommunityMembers.Add(new CommunityMember
                    {
                        CommunityId = communityId,
                        UserId = userId,
                        IsModerator = member == sample.Members[1]
                    });
            }
            for (var p = 0; p < sample.Posts.Length; p++)
            {
                var postId = DemoId(1000 + c * 100 + p);
                var createdAt = now.AddHours(-2 - c - p * 6);
                if (!postIds.Contains(postId))
                {
                    var (title, content) = sample.Posts[p];
                    db.Posts.Add(new Post
                    {
                        Id = postId,
                        CommunityId = communityId,
                        Title = title,
                        Content = content,
                        AuthorId = authors[sample.Members[p % sample.Members.Length]].Id,
                        CreatedAt = createdAt
                    });
                }
                var comments = c == 0 && p == 0 ? weekendReplies : replies[c];
                for (var r = 0; r < comments.Length; r++)
                {
                    var commentId = DemoId(10000 + c * 1000 + p * 20 + r);
                    if (commentIds.Contains(commentId)) continue;
                    db.Comments.Add(new Comment
                    {
                        Id = commentId,
                        PostId = postId,
                        Content = comments[r],
                        AuthorId = authors[sample.Members[(p + r + 1) % sample.Members.Length]].Id,
                        CreatedAt = createdAt.AddMinutes(5 + r * 5),
                        UpdatedAt = r == 1 ? createdAt.AddMinutes(20) : null
                    });
                }
            }
        }
        await db.SaveChangesAsync();

        // Give the original general feed a few conversations as well.
        var generalPosts = await db.Posts.Where(p => p.CommunityId == null && authors.Select(a => a.Id).Contains(p.AuthorId))
            .OrderBy(p => p.CreatedAt).ThenBy(p => p.Id).Take(10).ToListAsync();
        for (var p = 0; p < generalPosts.Count; p++)
        {
            for (var r = 0; r < 2; r++)
            {
                var id = DemoId(60000 + p * 10 + r);
                if (commentIds.Contains(id)) continue;
                db.Comments.Add(new Comment
                {
                    Id = id,
                    PostId = generalPosts[p].Id,
                    AuthorId = authors[(p + r + 1) % authors.Count].Id,
                    Content = replies[p % replies.Length][r],
                    CreatedAt = generalPosts[p].CreatedAt.AddMinutes(15 + r * 20)
                });
            }
        }

        var reportedPostId = DemoId(1002);
        var reporterId = authors[1].Id;
        if (await db.PublicPosts.AnyAsync(p => p.Id == reportedPostId)
            && !await db.PostReports.AnyAsync(r => r.PostId == reportedPostId && r.ReporterId == reporterId))
            db.PostReports.Add(new PostReport
            {
                Id = DemoId(90000),
                PostId = reportedPostId,
                ReporterId = reporterId,
                Reason = "Please check whether project promotion belongs in the weekly showcase.",
                CreatedAt = now.AddMinutes(-35)
            });
        await db.SaveChangesAsync();
    }

    // Stable identifiers keep startup seeding repeatable without replacing edited demo content.
    private static Guid DemoId(int value) => Guid.Parse($"ded00000-0000-4000-8000-{value:D12}");

    private sealed record DemoCommunity(string Name, string Description, int Owner, int[] Members, (string Title, string Content)[] Posts);
}
