# Castle Comet dialog

Every talk in Castle Comet, from waking up to the section rooms. **This file is the one to edit.** When you are done, run this from the repo root:

```powershell
node tools/dialog_doc.mjs import
```

That writes your changes into the prototype (`castle-comet.html`) and rebuilds the game's dialog data. Then run the tests (CLAUDE.md, Tests). `node tools/dialog_doc.mjs check` shows what would change without writing anything.

## How to read it

- `## Name · who` starts a person's talks. `### node` is one thing they say. The text under it is their line.
- `*(She coughs.)*` is an action, shown in italics.
- `{NAME}` and `{ROLE}` become your Keeper's name and Role.
- Each `- ` line is an answer you can pick: `- Words → node`. The arrow says where it goes.
- `**Serious:**` in front of an answer means only a Keeper with that Style sees it (Serious, Silly, Shy or Smug).
- After the arrow, `·` adds extras:
  - `warms bruxanna` makes that person like you more (the Journal shows it).
  - `Charm 12, miss → notesNo` rolls d20 + Charm against 12. A miss goes to the second node. It never blocks.
  - `counts for Serious` is a vote for that Style (the opening questions and the Role intros).
  - `clue: words` adds a Journal clue.
- Lines under a node, after its text:
  - `Next → node` moves on by itself when there are no answers.
  - `Face: wexler` shows that person's portrait for this line.
  - `Clue: words` adds a Journal clue when the line shows.
  - `Style picker` shows the four Styles to choose from.
  - `When:` is set in code. You can't change it here.
- `(no line)` means the node has no words of its own (the game draws a screen instead).

**Arrows that leave the talk** do something in the game: `close` ends it, `play:dig` starts a minigame, `room:scrap` walks to a room, `talk:wexler` or `talk:wexler:mission` opens someone else's talk, and words like `rest`, `chest`, `mirror`, `avatar`, `openchest`, `trip`, `redo`, `battle`, `future` are game actions. Keep those as they are.

**Safe to change:** any words, which answers a Style sees, who warms up, Charm numbers, clues, and where answers go. You can add answers and new nodes. **Careful:** the game opens some nodes by name (`start`, `q1`, `change`, `wake1`, `mission1`, `salvage1`, `mission`, `hurt`, `coins`, `rack`, `done`, `teach`, `wake`, `chest`, `mirror`, and the intro nodes `Brawler1` to `WhisperEnd`), so don't rename those.

Farluck Farm's talk (Cecil and the farm) is not in this file. It lives in `farluck-adventure.html`.

---

## The three questions (narrator) · `narrator`

### `q1`

Before you open your eyes, the light asks you three things. A stranger on the road looks lost. What do you do?

- Walk over and show them the way. → `q2` · counts for Serious
- Make a joke so they feel less lost. → `q2` · counts for Silly
- Point the way quietly, and smile. → `q2` · counts for Shy
- Tell them they're lucky you came along. → `q2` · counts for Smug

### `q2`

Someone thanks you in front of a whole crowd.

- Nod. It was the right thing to do. → `q3` · counts for Serious
- Take a big, silly bow. → `q3` · counts for Silly
- Turn red and look at your feet. → `q3` · counts for Shy
- Wave to them. You did do well. → `q3` · counts for Smug

### `q3`

It is the night before a hard day. How do you spend it?

- Check your gear twice. → `result` · counts for Serious
- Tell stories until everyone laughs. → `result` · counts for Silly
- Find a quiet spot under the stars. → `result` · counts for Shy
- Sleep well. You've got this. → `result` · counts for Smug

### `change`

Choose your Style. It adds one bonus answer to every talk, and some beings like it more than others.

Style picker

---

## Bruxanna Barr · `bruxanna`

### `start`

Light Keeper! You're up! Welcome to the Courtyard. That circle of crystals is the Teleportation Station, and that over there is all of the castle that works. Most of it, anyway.

- Why is it so empty? → `empty`
- What can I do to help? → `help`
- **Serious:** Then we'll build it back up together. → `warmS` · warms bruxanna
- **Silly:** Please tell me there's food that isn't paste. → `warmJ` · warms bruxanna
- **Shy:** (Look up at the planets drifting overhead.) → `shy`
- **Smug:** Lucky for you, I'm good at fixing things. → `smug`

### `empty`

Twenty of us were meant to come. Only a few made the launch. *(She coughs.)* I may have thought the launch crystals were a musical instrument and whoosh, off we went...

Next → `help`

### `warmS`

*(Her eyes go wide.)* Together! Oh, I like you. Here, I've been saving this jar of tar oil for someone like you.

Next → `help`

### `warmJ`

*(She grabs your hands.)* YES. That is my dream. Here, take my secret jar of tar oil for the building. Don't tell Wexler.

Next → `help`

### `shy`

*(She looks up with you.)* It's nice, isn't it? I come out here when the paste gets to be too much.

Next → `help`

### `smug`

Ooh, confident! Good. Wexler says the same thing, and then the station sparks at him.

Next → `help`

### `help`

The castle forms new rooms when someone brings it what it needs. Dig stone, wood and tar oil out of the rubble with Shnee, then build a Farm. Real food! Then a Kitchen! I am SO excited. Have you tried the nutrient paste yet? Please build a Kitchen!!!

- I'll start in the Scrap Yard. → `room:scrap`
- I'll go see Wexler first. → `wex`
- I'll look around on my own. → `bye`

### `wex`

He's at the station, humming at the crystals. Go easy on him. He's been calibrating for rotations.

- Talk to Wexler. → `talk:wexler`
- Later. → `bye`

### `bye`

Go gently, Light Keeper. The castle likes you already. I can tell.

### `wake1`

Welcome to the Castle Comet, {NAME}! Oh, you must be SO confused.

- Where am I? → `wake2`
- Did I... pass on? → `wakeGone`
- **Serious:** Tell me what happened. All of it. → `wakeS` · warms bruxanna
- **Silly:** Is this the afterlife? It smells like paste. → `wakeJ` · warms bruxanna
- **Shy:** (Sit up slowly and look around the room.) → `wake2`
- **Smug:** I knew I'd end up somewhere nice. → `wakeM`

### `wakeGone`

You did. Gently, I promise. You were helping someone at the very end, and that is exactly why you're here.

Next → `wake2`

### `wakeS`

*(She takes a big breath.)* All of it. Right. I like you already.

Next → `wake2`

### `wakeJ`

*(She gasps.)* It DOES! We live on nutrient paste. You and I are going to fix that. Here, take some supplies I've been saving.

Next → `wake2`

### `wakeM`

Ooh! Well, it WILL be nice. Once we fix it. Mostly.

Next → `wake2`

### `wake2`

I'm Bruxanna Barr, Bastion of luck and light and founder of the Castle Comet welcoming committee, so... Welcome! This is the Barracks: your bed for sleeping, storage chest to keep your goodies, a table and chair for planning, and a mirror to change your Talus avatar. The room formed itself from your memories when you opened the doors.

Next → `wake3`

### `wake3`

Allow me. I am Wexler Krosh Creadus, Perfector of Wisdom. The figures in the red cloaks... we believe they are the Legion of Starvos. They want to summon the death dragon to burn Talus away. Again...

Face: wexler
Next → `wake4`

### `wake4`

The laws of the universe will not let the Celestials reach down and fix it. Free will must stay free. So the Comet circles Talus and gathers those who passed on doing good. We call you Light Keepers.

Face: wexler

- What does a Light Keeper do? → `wake5`
- Why me? → `wakeWhy`
- **Serious:** Then I'll keep the light. Point me at the work. → `wake5` · warms wexler
- **Silly:** Do Light Keepers get snacks? → `wakeSnack`
- **Shy:** (Nod quietly. You already know you want to go back.) → `wakeNod` · warms wexler
- **Smug:** Light Keeper. It suits me. → `wake5`

### `wakeWhy`

Your kindness at the end. The Comet notices that kind of thing.

Face: wexler
Next → `wake5`

### `wakeSnack`

*(He looks at Bruxanna. She looks at the floor.)* ...Not yet.

Face: wexler
Next → `wake5`

### `wakeNod`

*(He nods back, and something in his face softens.)* Good. Then you already understand.

Face: wexler
Next → `wake5`

### `wake5`

You go back down to Talus and help! Stand against the Legion, help the folk of Talus, and clear the way for the Lightbringer. But first, the best part: you get to choose your new self. Go look in the long mirror!

- Look in the long mirror. → `avatar`

### `mission1`

Look at you, {NAME}! A brand new {ROLE}. I left a starter weapon, some cloth armor and three tins of nutrient paste in your chest. Put your gear on before you go! The paste won't win any prizes, but it heals a little in a fight. And just in time: Wexler says Farluck Farm needs help right away. The farmer's crops are failing.

- Open my chest. → `openchest`
- Go see Wexler. Farluck Farm can't wait. → `talk:wexler:mission`
- I'll look around first. → `close`

### `salvage1`

You're back! And look at all that: seeds, food and Cecil's own recipe! We can't grow or cook anything yet, though. Most of the castle fell down on the trip over. Salvage stone, wood and tar oil with Shnee in the Scrap Yard, and the castle can form a Farm. Then a Kitchen!

- To the Scrap Yard. → `room:scrap`
- I'll look around first. → `close`

### `hurt`

*(She hurries over with a tin.)* {NAME}! That looked like it hurt. Here, three more tins of nutrient paste. I put them with your things. Whatever knocked you down is still down there, but everything you did on the farm is still done.

- Send me back down. → `redo`
- I'll catch my breath first. → `close`

---

## Bruxanna in the Kitchen · `kitchen`

### `start`

My Kitchen! Well, our Kitchen. I have been waiting SO long to cook something with a flavor. Pick a recipe and keep the fire in the green.

- Let's cook. → `play:kitchen`
- How does it work? → `how`
- Later, Bruxanna. → `bye`

### `how`

Hold the bellows to heat the pot, let go to cool it. Keep the heat in the green band, and when I shout Stir, stir! Then we'll see how it tastes.

- Let's cook. → `play:kitchen`

### `bye`

Don't let the pot get lonely.

---

## Wexler · `wexler`

### `start`

Ah. A Light Keeper. Welcome. I am Wexler Krosh Creadus, Perfector of Wisdom. This is the Teleportation Station, and it is very nearly calibrated.

- Very nearly? → `nearly`
- Can I see your notes? → `notesOk` · Charm 12, miss → `notesNo`
- Can I go down to Talus? → `talus`
- **Serious:** Tell me what the colors on the map mean. → `map` · warms wexler
- **Silly:** Does it come with a seat belt? → `silly`
- **Shy:** You've been working hard on this, haven't you? → `kind` · warms wexler
- **Smug:** I'm sure I could calibrate it faster. → `smug`

### `nearly`

It almost exploded once. Twice. Bruxanna counts it as three, but the third was her fault.

Next → `talus`

### `map`

*(He brightens and hums at the crystals.)* Dull blue is an artifact of Icosa. Those dark shapes are where Fear has gathered. Write that down.

Clue: Wexler's map: dark shapes on the Talus map show where Fear has gathered.
Next → `talus`

### `kind`

*(He pauses.)* ...Yes. Thank you for noticing. Here. My notes on Farluck Farm. Something is hammering under the hill.

Clue: Wexler's notes: something is hammering under the hill near Farluck Farm.
Next → `talus`

### `notesOk`

Well, since you asked properly. *(He shows you a page.)* Claw marks on the fence posts near Farluck Farm. I don't like it.

Clue: Wexler's notes: claw marks on the fence posts near Farluck Farm.
Next → `talus`

### `notesNo`

My notes are private. And smudged. Mostly with paste.

Next → `talus`

### `silly`

*(He frowns at the crystals.)* ...I'll add it to the list.

Next → `talus`

### `smug`

*(He rubs his brow just below one horn.)* You are welcome to try. From a distance.

Next → `talus`

### `talus`

Farluck Farm needs help, and it cannot wait for the castle to be finished.

- Tell me about it. → `mission`
- Soon. → `bye`

### `bye`

Mind the crystals. They are more sensitive than they look.

### `mission`

Farluck Farm, below the forest. The crops are failing, plague gremlins are in the fields, and something is hammering under the hill. Help the farmer. It's a good place to learn. My beam sets you down at the old landing stones above the farm, but it only goes one way. There are no Icosa Crystals out there, only in the towns. So take this Return Shard. Crack it any time and it pulls you, and your Pack, home.

- Send me down. → `trip`
- Not yet. → `close`

### `hurt`

My crystals felt that one land, {NAME}. That looked like it hurt. Bruxanna sent three more tins of nutrient paste. They are with your things. The farm remembers everything you did, so you can walk right back to it.

- Send me back down. → `redo`
- Give me a minute. → `close`

---

## Shnee · `shnee`

### `start`

This whole wall fell down on the trip over. Lots of good stuff under it! I'll tell you how close you are. Three dots, cold. A question mark, warmer. Exclamation marks, right next to it!

- Let me dig. → `play:dig`
- Any tips? I'll share what I find. → `tipOk` · Charm 12, miss → `tipNo`
- **Serious:** What does the castle need to build a room? → `serious`
- **Silly:** Exclamation marks! Can I shout them too? → `silly` · warms shnee
- **Shy:** (Pick up a shovel and wait to be told where.) → `shy`
- **Smug:** I'll find the best stuff. I always do. → `smug` · warms shnee

### `tipOk`

*(Shnee leans in.)* Start in the middle and work out. Here, a good chunk of stone for being polite.

Next → `dig`

### `tipNo`

Tips? The tip is: dig. Ha!

Next → `dig`

### `serious`

Stone and wood for walls, skin for doors and roofs, and tar oil to seal it all. The castle does the rest. It's clever like that.

Next → `dig`

### `silly`

*(Shnee cackles.)* Yes! Loud as you like. Take an extra dig, for spirit.

Next → `dig`

### `shy`

Ha, a quiet one. Anywhere you like, friend. The rubble doesn't bite.

Next → `dig`

### `smug`

Ooh, a challenge! I like you. An extra dig, then. Prove it.

Next → `dig`

### `dig`

Stone, old wood, jars of tar oil, sometimes a lump of colored ore. The old supply crates are buried here too, with seed pouches inside. Find the cache and you'll get seeds. Once, a Crit Shard. A D20 decides what the rubble gives you.

- Let me dig. → `play:dig`
- Maybe later. → `bye`

### `bye`

The rubble's not going anywhere.

---

## Faux · `faux`

### `start`

Oh! Soil! Water! I didn't think anyone would ever build this. I'm Faux. I used to keep the seed vault, before the launch went sideways.

- How do I grow things here? → `how`
- Let's plant. → `play:farm`
- **Serious:** Teach me properly. I want the harvest to be good. → `warm` · warms faux
- **Silly:** Do plants on a comet grow upside down? → `silly`
- **Shy:** (Kneel and press your hand into the soil.) → `shy` · warms faux
- **Smug:** I have a gift with plants. They love me. → `smug`

### `how`

Plow a plot, plant a seed, and give it a bucket from the well each day. Rest a night in the Barracks and it grows. When a plot glows, harvest it within two days or it wilts. One day we can dig a channel from the ice spring.

- Let's plant. → `play:farm`

### `warm`

*(Faux beams.)* Then I'll tell you the secret: talk to them. Your harvests will be better for it.

Next → `how`

### `shy`

*(Faux kneels beside you, quiet.)* You feel it too. Good. The soil will like you.

Next → `how`

### `silly`

Only on Tuesdays. We don't have Tuesdays here, so you're safe.

Next → `how`

### `smug`

They love water more. But we'll see!

Next → `how`

### `bye`

Come back when the plots glow.

---

## The Barracks · `you`

### `start`

The Barracks. A long wooden table, and the doors to your own room. It still looks the way you remembered it.

- Rest a night. → `rest`
- Open your chest. → `chest`
- Look in the mirror. → `mirror`
- Leave. → `close`

### `chest`

(no line)

- Close it. → `close`

### `mirror`

(no line)

- Change my Style. → `restyle`
- Leave it be. → `close`

---

## Create Your Past: the Role intros · `past`

### `Brawler1`

Dawn in the Hinon training yard. You teach a row of children the first Que Bao stance: soft knees, open hands, steady breath.

- Show the stance slowly, one part at a time. → `Brawler2` · counts for Serious
- Wobble on purpose until they giggle. → `Brawler2` · counts for Silly
- Show it without words and let them copy. → `Brawler2` · counts for Shy
- “Watch the master.” → `Brawler2` · counts for Smug

### `Brawler2`

Three figures in dark red cloaks cross the yard into an old shack. After they enter, a red glow and a dark fog spills out from the doorway. The children freeze.

- “Behind me, everyone. Stay together.” → `Brawler3` · counts for Serious
- “New lesson! It's called Running Away!” → `Brawler3` · counts for Silly
- Gather them close and walk them to the gate. → `Brawler3` · counts for Shy
- “Class, watch how a master handles fog.” → `Brawler3` · counts for Smug

### `Brawler3`

Your eldest student copies your stance and steps toward the cloaks to protect the others.

- Kneel to their level. “Brave is also knowing when to go. Lead them out.” → `BrawlerEnd` · counts for Serious
- “Great form! Terrible timing! Gate, please!” → `BrawlerEnd` · counts for Silly
- Squeeze their shoulder and point to the gate for them to lead the others away. → `BrawlerEnd` · counts for Shy
- “Leave the scary part to the master.” → `BrawlerEnd` · counts for Smug

### `BrawlerEnd`

Your student leads the little ones out the gate, holding hands in a line. You run into the shack after the cloaks and are met with a flash of heat and pain that softens into the warm, golden light of Love...

Clue: From your past life: red cloaks went to a shack outside Hinon.
Next → `future`

### `Champion1`

Night watch at the mayor's manor in Hinon. While checking the perimeter, you notice the cellar door is slightly ajar and the lock is busted on the ground.

- Draw your blade and step inside, shield first. → `Champion2` · counts for Serious
- “Somebody forgot their key. Better help them find it.” → `Champion2` · counts for Silly
- Pocket the broken lock and creep down the steps. → `Champion2` · counts for Shy
- “Breaking into the mayor's manor? On my watch?” Kick the door wide open. Let them hear you coming. → `Champion2` · counts for Smug

### `Champion2`

Behind a disturbed grain shelf is a hidden stair that leads down to a small library and an empty lectern, as if a book was just taken. Three figures in dark red cloaks are leaving through a wall that glows like lava.

- Raise your shield. “Turn around, slowly. Come with me the easy way, or the hard way...” → `Champion3` · counts for Serious
- “Excuse me, you forgot to sign that book out! Now you go to jail.” → `Champion3` · counts for Silly
- Stay in the shadows and follow them. → `Champion3` · counts for Shy
- “Three of you? Hardly fair. For you.” Slam your sword and shield together to taunt them. → `Champion3` · counts for Smug

### `Champion3`

One cloak trips on the stair and is left behind. It looks up at you, defiant, as the glowing wall starts to close.

- Offer your hand. “Come with me. No one has to be hurt.” → `ChampionEnd` · counts for Serious
- “That's what you get for running in a library.” Then try to help them up. → `ChampionEnd` · counts for Silly
- Say nothing. Just hold out your hand. → `ChampionEnd` · counts for Shy
- Sheathe your sword. “You're not worth a fight. They left you, now come with me.” → `ChampionEnd` · counts for Smug

### `ChampionEnd`

The figure looks at you, then back at the glowing wall. As it reaches for you, their eyes glow red and a fireball engulfs you in hot pain, but the heat melts into the soft golden light of Love...

Clue: From your past life: the red cloaks stole a book from a hidden library under the mayor's manor.
Next → `future`

### `Maverick1`

Evening at the edge of the forest above Farluck Farm. You're bringing a farm's strayed sheep home at dusk. Two found, one lamb still missing.

- A job half done isn't done. Find the last one. → `Maverick2` · counts for Serious
- “Baa-ck home soon, girls. Get it? Baa-ck?” → `Maverick2` · counts for Silly
- Leave the sheep at the farm gate later, and slip off before anyone thanks you. → `Maverick2` · counts for Shy
- Lucky for them, the best tracker on the hill took the job. → `Maverick2` · counts for Smug

### `Maverick2`

Little hoofprints lead east into the rocks, beside boot prints and the drag of long cloaks. There! The lamb, nibbling grass by a big red rock, and the rock face glows red and melts away! The lamb bolts, right into a snare hidden in the grass.

- Cut it free. Quick and clean. → `Maverick3` · counts for Serious
- “Shh, shh. You're much too fluffy for this.” → `Maverick3` · counts for Silly
- Kneel, and hum low until it stops shaking. → `Maverick3` · counts for Shy
- “Hold still. I'm extremely good at this.” → `Maverick3` · counts for Smug

### `Maverick3`

The lamb is free but frozen with fear. Figures in dark red cloaks step out of the glowing tunnel and turn toward the lamb, and toward you.

- Send the lamb running home, then loose a shot into the stone above the cloaks. → `MaverickEnd` · counts for Serious
- “Over here, red cloaks! Bet you can't catch me!” → `MaverickEnd` · counts for Silly
- Tuck the lamb into the ferns, nudge it downhill, and stay behind so it can slip away. → `MaverickEnd` · counts for Shy
- Shoot the rock above them. One arrow, perfect. Obviously. → `MaverickEnd` · counts for Smug

### `MaverickEnd`

The lamb runs down the hill toward the farm. The cloaks rush toward you throwing fire that engulfs you in brief pain that is replaced by the calm glowing light of Love...

Clue: From your past life: Red cloaks emerged from melting rocks near a farm.
Next → `future`

### `Soul Seer1`

Market day in Hinon. You sell teas, salves and remedies from a small stall, and everyone wants advice with their purchase.

- Ask each customer what's wrong before selling anything, then label every pouch clearly and explain the dose. → `Soul Seer2` · counts for Serious
- “This one cures hiccups. This one causes them. Don't mix them up.” → `Soul Seer2` · counts for Silly
- Hand over the right pouch with a small smile. → `Soul Seer2` · counts for Shy
- “Best remedies in Hinon. Ask anyone.” → `Soul Seer2` · counts for Smug

### `Soul Seer2`

A stranger in a dark red cloak asks for all your sleeproot and won't say what's wrong. They pay with one heavy black coin stamped with a red dragon. The moment it touches your palm, you see it: a valley on fire, a huge shadow with wings, and an army of death with glowing red eyes. Then the market is back, and the stranger is watching you.

- Close your hand on the sleeproot. “I can't sell you this. Who is it for?” → `Soul Seer3` · counts for Serious
- “Do you have anything smaller? And less cursed?” → `Soul Seer3` · counts for Silly
- Slide the coin back across the table and shake your head. → `Soul Seer3` · counts for Shy
- Flip the coin back to them. “I only take real money.” → `Soul Seer3` · counts for Smug

### `Soul Seer3`

The stranger takes the sleeproot and leaves the coin on your table. Before you can hide it, the baker's child picks it up to look. Their eyes go wide and blank, and they start walking toward the lane where the stranger went, as if pulled on a string.

- Kneel in front of them and call their name until they hear you. Take the coin out of their hand and hold it yourself. → `Soul SeerEnd` · counts for Serious
- “Finders keepers doesn't count for cursed things!” Grab the coin. → `Soul SeerEnd` · counts for Silly
- Walk beside them, a hand on their shoulder, steering them back. Gently open their fingers and slip the coin away. → `Soul SeerEnd` · counts for Shy
- “That's mine, little one. I handle the scary ones.” Pluck the coin away. → `Soul SeerEnd` · counts for Smug

### `Soul SeerEnd`

The child blinks, yawns and runs home. You follow the cloaked figure down the lane and see it enter an abandoned building. When you open the door, a blast of heat and pain envelope you briefly but is replaced with the soft golden light of Love...

Clue: From your past life: the red cloaks bought all of the sleeproot in Hinon.
Next → `future`

### `Whisper1`

You run small errands in the Umatu night market for stallholders who trust your quick feet. Tonight it's a covered basket for the spice seller at the far end, and you were told not to peek.

- Carry it straight there. A job is a job. → `Whisper2` · counts for Serious
- Sniff it thoroughly. That's not peeking. → `Whisper2` · counts for Silly
- Deliver it without being seen at all. → `Whisper2` · counts for Shy
- “Fastest delivery in Umatu. Time me.” → `Whisper2` · counts for Smug

### `Whisper2`

The old noodle seller, who has fed you since you were small, is not at their stall. Her pot is boiling over, her coin box is untouched, and one red thread is caught on the counter.

- Take the pot off the fire and follow the trail of spilled broth into the alley. → `Whisper3` · counts for Serious
- “She would never leave noodles. Something is very wrong.” Eat one noodle for strength, then investigate. → `Whisper3` · counts for Silly
- Pocket the red thread and search the alleys quietly. → `Whisper3` · counts for Shy
- “Nobody takes my noodle lady. One thread? That's all the clue I need.” → `Whisper3` · counts for Smug

### `Whisper3`

In the alley behind the market, a stone wall glows red and people are being walked through it, half asleep. The noodle seller is next in line. Two beings in red cloaks block the way.

- Step out of the shadows, daggers drawn. “Let her go. Now.” → `WhisperEnd` · counts for Serious
- “Evening! Is this the line for noodles? No? Then give me back my noodle lady.” → `WhisperEnd` · counts for Silly
- Appear behind the guards without a sound and lay a blade flat on one's shoulder. → `WhisperEnd` · counts for Shy
- “Two of you? I'll go easy.” Spin your daggers. → `WhisperEnd` · counts for Smug

### `WhisperEnd`

You get the jump on one of them, but as you see the noodle lady run free, the other cloak's eyes glow red and a bolt of fire consumes you. Heat and pain is replaced by the calming golden light of Love...

Clue: From your past life: red cloaks walked sleeping people through a glowing wall behind the Umatu night market.
Next → `future`

---

## boutique · `boutique`

### `start`

You made it! Lovely. Welcome to my shop. Your Crit Dice connect your soul to the Comet. Sometimes you Crit, sometimes you Fail, and every choice rides on the roll. So it might as well look fabulous!

Face: bruxanna

- Show me the dice. → `close`
- What are Icosa Coins for? → `coins`

### `coins`

Looks only! Dice, decorations, the fun stuff. Never power. You earn them helping out around the castle and on Talus.

Face: bruxanna

- Show me the dice. → `close`

---

## Treywind · `treywind`

### `start`

You may think this is fun, or cool, but this is serious. Talus is hurting! If the Legion calls Starvos down, worlds will burn. Are you ready? COME AT ME THEN!

When: the first time after the Creek Caves, it opens `wake` instead

- Teach me something new. → `teach`
- I'm ready. → `rack`
- How does a fight work? → `how`
- **Serious:** Let's do this properly. → `rack`
- **Silly:** Can we hug it out instead? → `hug`
- **Shy:** (Pick up a practice weapon and wait.) → `rack`
- **Smug:** Try to keep up. → `smug`

### `how`

Everyone rolls D20 plus Speed to see who goes first. On your turn you get a free Move and 2 actions: attack, use your ability (once a round), use your Feature (once a fight), an item, or Defend.

Next → `rack`

### `hug`

*(Treywind stares.)* ...After. Maybe. Weapon first!

Next → `rack`

### `smug`

HA! I like you. I'm still going to knock you over.

Next → `rack`

### `rack`

Georgia left a rack of training weapons. Pick one that fits your role, and take some cloth armor.

- Go to the weapon rack. → `weapons`

### `done`

Sweet Sassy Mollassy, you do pack a wallop! We may give the Legion some trouble after all. Come back any time you want to practice.

- To the Courtyard. → `yard`
- Again! → `battle`

### `wake`

You found me. Down in the vines, in the dark. *(Treywind is quiet for a moment.)* Thank you. I woke up here, on the Comet, like you did. Tell Cecil I'm all right now. He'll know what it means.

Clue: Treywind is awake on the Comet, reborn as a Light Keeper.

- I will. → `start`
- **Serious:** Welcome back, Trey. → `start` · warms treywind
- **Silly:** You owe me a lantern. Kidding! Keep it. → `start` · warms treywind
- **Shy:** (Give Treywind a hug.) → `start` · warms treywind
- **Smug:** Lucky for you I'm good with caves. → `start`

### `teach`

You beat a cave full of Fear. You're ready for more. Pick one, and we'll drill it until it's yours.

- Show me. → `learn`
- Later. → `start`

---

## Georgia · `georgia`

### `start`

Howdy, newbie. Welcome to the heat. I am Georgia, and this is the Georgia Forge. You will treat her well. It is not complicated: you bring material, you smash material, you get shiny new thing. Simple. You try.

- Show me what I can make. → `close`

---

## Tata · `tata`

### `start`

A customer! Or a new worker? Either way, grab an apron. Brews must be made in under 20 seconds, and the stage is open for anyone brave enough to perform.

- I'll help out. → `close`

---

## Meya · `meya`

### `start`

Ah. You have the look of someone who wants their sword to glow. Bring me a hunk of the material it is made from, Lyr Dust, and some enhanced water, and we will talk.

- I'll come back with all that. → `close`

---

## Sloan · `sloan`

### `start`

Breathe in. Breathe out. Talus is loud, and the Comet is quiet. Trace the healing symbols with me, and burn a little incense, and your worries get smaller.

- Thank you, Sloan. → `close`
