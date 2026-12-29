# Michael's feedback on setup A, transcript

From https://youtu.be/hcRfttt8v1Y (Dec 29, 3:45). Transcribed by Whisper, so a few words are wrong: "conservative event" is probably "conservative amount", "ball nose" is T6 (the bull nose) and "helix port" is "helix bore".

- 0:00.0 Could you rewind a little bit and just repeat that? So I can see the geometry it's selected right here.
- 0:08.0 I can come into the tool. I can see the spindle speed. I can see the chip load, the feed rate,
- 0:14.6 surface speed from a bunch of different ways of defining how fast the tool is going to turn and
- 0:18.7 how fast it's going to move. It did pick the right tool number from the tool library,
- 0:23.5 so it's the tool that's already inside the machine. I don't have to adjust the tool numbers
- 0:28.6 or anything. It's got the tool holder defined up here. I cut parameters. This is how far across
- 0:35.8 it's going to cut each time. This is how much it's going to leave on the floor in this operation
- 0:39.9 before it finishes with something else. Depth cuts. This is pretty light depth stuff. I
- 0:45.5 don't know why it picked that number. This specific tool might be happier if that's actually
- 0:51.0 closer to 50 thou, but 35 thou should be okay. Depth is just cutting to the top.
- 0:58.6 This might be a little bit interesting. I might have to talk to it about redefining
- 1:05.8 the work coordinate system because right now it has the work coordinate system set below the stock
- 1:12.5 and I can't probe below the stock where the part is. I can probe off of the top of
- 1:18.2 parallel so I can probe off the top of the stock. I can't probe off of where the part will be.
- 1:27.0 We might need to talk to it about that stuff.
- 1:32.3 I like how the name is just an instruction for the plane it's working with.
- 1:37.4 Coolant's on. That's all good. That's just the facing. It looks like it did another
- 1:43.6 facing operation. I assume this takes off a little bit, but left. Contour should have very
- 1:49.8 similar selection. Lead out. It does pick some pretty random numbers on here,
- 1:57.8 but they work. They're not bad so long as they're not crashing into the jaws.
- 2:08.4 At this point, maybe on top of the stock will be available. It's using the half inch ball nose.
- 2:18.5 This is aluminum, right? This is actually a pretty conservative event for aluminum.
- 2:25.5 I would run it twice as fast with the same chip load, but I'd rather it was conservative
- 2:30.7 than ambitious. You can see it's got a helix port. It's another kind of tool path.
- 2:38.4 Now it's selected the hole. Looks like it selected a point in connection with the hole
- 2:44.9 rather than the hole itself. It doesn't matter as long as it works. This is the
- 2:50.2 right tool number again. I'll remember that one. It might want to increase the chip load slightly,
- 2:57.6 but that might depend on how some other things in here are defined.
- 3:01.6 Yeah, so it's mostly just the helix, so maybe whatever. Chip load's probably fine.
- 3:17.2 I can't see anything immediately in there though. I'm like, yeah, that's going to be bad other
- 3:21.2 than the work coordinate issue. It's setting the work coordinate in a location that doesn't
- 3:26.1 yet exist to be probed. I can adjust it a little bit. If I know how much I want it to take off,
- 3:34.3 I can probe and then adjust the work coordinate on the machine manually and lower it a little bit
- 3:41.4 more.
