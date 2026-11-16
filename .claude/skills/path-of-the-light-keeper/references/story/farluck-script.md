# Farluck Farm script (first quest)

Pulled from prototypes/html/farluck-adventure.html. Scenes: clearing (old landing stones), lane (farm lane), yard (Cecil's farmyard and seed shed). [say] is a narration line, [note] is a Journal note.


### Scene: clearing

*Place name:* The old landing stones

- [say] A ring of old standing stones, still faintly glowing where Wexler's beam set you down. The beam only works one way. To go home, break your Return Shard, or find an Icosa Crystal in a town.
- [say] You stand in the middle and wait. Nothing. The stones are for landing, not leaving.
- [say] "Wexler? Can you hear me?" A pebble falls off one stone. Probably not an answer.
- [say] Just a branch now.
- [say] A thread of dark red cloth, snagged on a twig. Someone in a red cloak passed this way.
- [say] You already have it.
- [say] Red cloak thread
- [say] A red cloak thread, snagged near the landing stones.
- [say] You tuck the red thread into your Pack.
- [note] A red cloak thread, snagged near the landing stones.
- [note] You tuck the red thread into your Pack.
- [say] You tuck the red thread into your Pack.

### Scene: lane

*Place name:* Farm lane

- [say] Rows of Gorgrain, brown and brittle. Whatever grain was here has been nibbled to stubs.
- [say] Nothing left worth taking. Not even a seed.
- [say] A patient scarecrow. Its straw hat has little bite marks in it.
- [say] "Seen anything strange?" The scarecrow keeps its secrets.
- [say] Tiny clawed prints, smudged red and black. They lead toward the farmyard, and they smell like old cabbage.
- [say] Red and black clawed prints in the fields: some kind of gremlin.
- [note] Red and black clawed prints in the fields: some kind of gremlin.

### Scene: yard

*Place name:* Farluck Farm

- [say] A snug farmhouse with a smoking chimney. It smells like bean soup.
- [say] "Make yourself at home after," Cecil calls. "Gremlins first."
- [say] It's not your house. Maybe talk to the farmer first.
- [say] You lean over the well. It's bone dry. From somewhere deep below comes a faint, steady hammering.
- [say] The well at Farluck Farm is dry, and something is hammering deep under it.
- [note] The well at Farluck Farm is dry, and something is hammering deep under it.
- [say] You drop a pebble. Clack. No splash.
- [say] Best not.
- [say] The shed is quiet now. Seed sacks lie chewed open on the floor.
- [say] The shed door rattles. Something inside squeaks. Maybe ask the farmer about it first.
- [ask] The door rattles. Squeaking, chewing, and a smell like old cabbage. Open it?
- [say] You step back. The squeaking gets louder.
- [say] Nothing special.
- [say] Using the ${it.toLowerCase()} on that doesn't do anything useful.
- [say] It doesn't answer.
- [say] You can't take that.
- [say] Nothing happens.
- [say] Nothing special.

### talkCecil()

- [say] "Plant those seeds somewhere they'll be loved," Cecil says. "And come back. I've a feeling about that well."
- [say] "The shed," Cecil says, nodding at it. "They're in there chewing my last seeds."
- [ask] "Well now, a stranger who came down from the old stones on the hill! I'm Cecil, and this is Farluck Farm, what's left of it. Gremlins got into my seed shed, and the well's gone dry besides."
- [say] "Three of the little biters, I reckon," Cecil says. "Drive them off and I'll make it worth your while. Shed's over there."

### startBattle()

- [say] You pull the door open, and three plague gremlins burst out!
- [say] Everything goes bright, and the Comet pulls you home... (In this mockup you land back at the stones instead. In the full game, your Pack stays by the seed shed for one trip back to get it.)
- [say] The gremlins scurry off into the fields, squeaking. Cecil waves you over.

### giveGifts()

- [ask] "Well I'll be! Not a scratch on the shed, either. Here: the last of my seeds, some soup for the road, and how to make it. My grandmother's recipe, so don't go changing it."
- [ask] "Thank you, Cecil."
- [note] Cecil let you mark his hearth: a way home to the Comet, and a place to land next time.
- [toast] Gifts from Cecil
- [toast] Gorgrain and Char Bean seeds, 2 Char Bean Soup, and his recipe. Use them once you build the Farm and Kitchen.
- [note] Cecil's gifts: seeds for the Farm, a recipe for the Kitchen.
- [toast] Hearth anchor: Cecil's farm
- [toast] "Mark my hearth, friend. Come and go as you need." Use the farmhouse to go home.
- [toast] New quest: The dry well
- [toast] Find out what is hammering under Farluck Farm.
- [say] Cecil's gifts are in your Pack. Open it to see them.

### missionDone()


### goHome()

- [ask] Rest your hand on the warm hearthstone and go home to the Castle Comet?
- [ask] Go home to the Comet.
- [ask] Not yet.
- [ask] Break your Return Shard and go home now, with everything in your Pack?
- [ask] Break your Return Shard and leave the farm now? Your Pack comes with you, but Farluck still needs help.

### finishHome()

- [say] The hearth glows, the farmhouse fades, and
- [say] The shard cracks with a chime, light folds around you, and
- [say]  you're home on the Comet. (In the full game, the castle takes your Pack and gifts from here.)
- [toast] ${who} warmed to you
- [toast] ${o[1]} works on ${who}.
- [say] No Return Shard left. Find a hearth or a town's Icosa Crystal.

### Return trips

- [say] *Back at Farluck.* You step out of the light by Cecil's warm hearth. He looks up from his soup. "Back already? That well's still dry, friend."
- [say] *Chapter 1.* Wexler's beam sets you down on a ring of old landing stones. Somewhere east, a chimney is smoking. Look around, then follow the path. Your Return Shard can take you home any time.

## Cecil's answer choices

```js
function talkCecil(){
  if(flags.cleared && !flags.gifts) return giveGifts();
  if(flags.cleared) return say("\"Plant those seeds somewhere they'll be loved,\" Cecil says. \"And come back. I've a feeling about that well.\"");
  if(flags.met) return say("\"The shed,\" Cecil says, nodding at it. \"They're in there chewing my last seeds.\"");
  flags.met=1;
  ask("Cecil","\"Well now, a stranger who came down from the old stones on the hill! I'm Cecil, and this is Farluck Farm, what's left of it. Gremlins got into my seed shed, and the well's gone dry besides.\"",[
    ["\"I'm here to help. Tell me what you need.\"",""],
    ["\"Gremlins? How many are we talking?\"",""],
    ["\"Dry wells and hungry gremlins. Sounds like a bad week.\"","Serious"],
    ["\"Don't worry, Cecil. I'm great with pests. I've been called one.\"","Silly",null,true],
    ["(Quietly roll up your sleeves and nod toward the shed.)","Shy",null,true],
    ["\"Lucky you. You got the best Light Keeper on the Comet.\"","Smug"]],
    ()=>say("\"Three of the little biters, I reckon,\" Cecil says. \"Drive them off and I'll make it worth your while. Shed's over there.\""));
}
```
