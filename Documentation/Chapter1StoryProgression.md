# Chapter 1 story progression

Jamadagni’s Ashram opens with a short family scene. Speak with the family and the settlement disciple, draw water beside the hut, and bring it to Renuka. Follow the calf’s tracks from the cattle gate and stay near it as it makes its way home.

The brothers teach two light unarmed strikes. Jamadagni follows with a heavy-strike lesson at his practice post. The brothers use Parashurama’s body and clothing meshes with bare heads, different sash colors, and distinct wrist cuffs. Their running route crosses the timber bridge and ends at the clay range. The borrowed bow becomes available when the player finishes the route. Three distinct clay hits finish training and open the forest. The range also offers a timed moving-target challenge with a best score per player profile.

Jamadagni sends the player for herbs along the forest trail, at the lower waterfall, and beyond the clearing. The clearing entrance saves a checkpoint after two herbs. The tiger guardian telegraphs a charge, takes increased damage during recovery, and adds a ground slam at half health. Two smaller tigers join the encounter. Defeat resets the pack and restores the player at the checkpoint. Victory persists and permits the final herb pickup.

After the herbs are returned, Jamadagni explains Bhargavastra. Interact at the firing line to perform the guided arrow-rain cast. The first landing completes the lesson. Talk to him again to learn Kālastambhanāstra, then use the firing line to stop a moving target with a guided shot. The guided casts are available only in these interactions. General Astra and Parashu progression stay gated during Chapter 1.

Pass the exposed crossing, place the wood at the summit, and use the existing stillness interaction. The ending fades the score and wind during the valley reveal before returning to chapter selection. Optional interactions include the Shiva Temple bell, the banyan story, the waterfall overlook, and mountain reflection.

## Scene integration and saves

The Chapter 1 scene installs the route and activities automatically. It reuses the authored valley, NPCs, camera, interaction controls, bow and enemy systems. New story objectives use the existing journal, and saved pickups use stable source IDs. The tiger prefab retains its GUID after moving to Resources so the chapter can spawn it at runtime.

The journal reads versions one through three of the save data using the existing story namespace. Previously finished chores, training, herb return, ascent, and ritual receive the matching new milestones. Existing completion does not replay the ending. The moving-target best score is independent of story progress.

## Verification

The Editor menu **Tools > Tapasya > Chapter 1 > Validate Story Progression** exercises quest gates, distinct pickups, checkpoint persistence, the required lesson, the single ending event, and saves from before training, after herb return, and after completion. A full touch and desktop Play Mode pass is still needed to assess collision, camera framing, and encounter tuning.
