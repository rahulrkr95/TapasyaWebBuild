# NPC voice recording script — English and Hindi

Square brackets contain voice delivery cues for the recording script only; do not include them in game subtitles or the Spoken Lines text used for matching. English preserves the current game dialogue; Hindi provides a natural spoken translation in Devanagari. Delivery cues remain in English in both versions. Preview each generated recording to check the delivery cues are interpreted as intended.

Record separate English (-en.wav) and Hindi (-hi.wav) files for each line: 24 recordings in total, before any separate brother voice variants. Record one clean WAV per line, without music. 48 kHz mono is recommended. The four elder brothers currently share the same text; record four versions if they need distinct voices.

| Character | Recording files | English — ElevenLabs script | Hindi — ElevenLabs script |
|---|---|---|---|
| Sage Jamadagni | `father-01-en.wav` / `father-01-hi.wav` | [calm] Rama, I am Jamadagni, your father. Learn patience and kindness here. Meet your mother Renuka and our settlement disciple. | [calm] राम, मैं तुम्हारा पिता जमदग्नि हूँ। यहाँ धैर्य और करुणा सीखो। अपनी माता रेणुका और हमारे आश्रम के शिष्य से मिलो। |
| Sage Jamadagni | `father-02-en.wav` / `father-02-hi.wav` | [pleased] These sacred herbs will serve our ritual. You may now follow the mountain path to the summit. | [pleased] ये पवित्र जड़ी-बूटियाँ हमारे अनुष्ठान में काम आएँगी। अब तुम पर्वतीय मार्ग से शिखर तक जा सकते हो। |
| Sage Jamadagni | `father-03-en.wav` / `father-03-hi.wav` | [serious] Gather the three sacred herb bundles along the forest route, then return to me. | [serious] वन के मार्ग से पवित्र जड़ी-बूटियों की तीन पोटलियाँ इकट्ठी करो, फिर मेरे पास लौट आओ। |
| Sage Jamadagni | `father-04-en.wav` / `father-04-hi.wav` | [serious] Follow the mountain path. At the summit, prepare yourself for the sacred fire. | [serious] पर्वतीय मार्ग पर आगे बढ़ो। शिखर पर पहुँचकर पवित्र अग्नि के अनुष्ठान के लिए स्वयं को तैयार करो। |
| Sage Jamadagni | `father-05-en.wav` / `father-05-hi.wav` | [thoughtful] Strength begins with service, patience, and care for others. | [thoughtful] शक्ति की नींव सेवा, धैर्य और दूसरों की देखभाल में है। |
| Renuka | `mother-01-en.wav` / `mother-01-hi.wav` | [warmly] My son Parshuram, welcome home. Our family and settlement care for one another. | [warmly] मेरे पुत्र परशुराम, घर में तुम्हारा स्वागत है। हमारा परिवार और आश्रम के लोग एक-दूसरे का ध्यान रखते हैं। |
| Renuka | `mother-02-en.wav` / `mother-02-hi.wav` | [gently] Please bring water from beside our hut and care for the cows at the cowshed. | [gently] हमारी कुटिया के पास से जल ले आओ और गौशाला में गायों की देखभाल करो। |
| Renuka | `mother-03-en.wav` / `mother-03-hi.wav` | [grateful] Thank you for helping our household, Rama. | [grateful] घर के कामों में हाथ बँटाने के लिए धन्यवाद, राम। |
| Elder Brothers 1–4 | `brother-01-en.wav` / `brother-01-hi.wav` | [encouraging] Come, little brother. Follow the training route across the clearing. Practice steady movement and balance. | [encouraging] आओ, छोटे भाई। खुले मैदान से होकर अभ्यास के मार्ग पर चलो। सधे हुए कदमों और संतुलन का अभ्यास करो। |
| Ashram Disciple | `disciple-01-en.wav` / `disciple-01-hi.wav` | [cheerfully] Welcome, Parshuram. This is our settlement beside your father's hermitage. Speak with your family; use Interact to help and explore. | [cheerfully] स्वागत है, परशुराम। यह तुम्हारे पिता के आश्रम के पास हमारी बस्ती है। अपने परिवार से बात करो। लोगों की सहायता करने और यहाँ की जगहों को जानने के लिए इंटरैक्ट बटन दबाओ। |
| Forest Dweller | `forest-dweller-01-en.wav` / `forest-dweller-01-hi.wav` | [cautious] Explore the marked forest clearing and return. Follow the gathering route. | [cautious] वन में चिह्नित खुले स्थान तक जाकर लौट आओ। जड़ी-बूटियाँ इकट्ठी करने वाले मार्ग पर ही चलना। |
| Mountain Sage | `mountain-sage-01-en.wav` / `mountain-sage-01-hi.wav` | [calm] Pause at the nearby resting point. Let your attention settle, then return. | [calm] मार्ग के पास बने विश्राम-स्थल पर कुछ देर ठहरो। मन को शांत होने दो, फिर लौट आओ। |

The Forest Dweller and Mountain Sage use their introduction text in the current childhood flow. Other legacy introduction/reminder/thanks fields are not read for the four main character roles.

## Assigning recordings

The Hindi recordings in Assets/Tapasya/Audio/Dialogues/Hindi are integrated through Assets/Resources/HindiNpcVoices.asset. The 12 supplied MP3/WAV files use the base recording names (father-01, mother-01, etc.). All four elder brothers share brother-01. English subtitles and exact text matching remain unchanged; only Hindi audio is currently supplied. Per-NPC Spoken Lines overrides take precedence over the shared library.

Playback starts once when a conversation opens, follows Effects volume and audio pause, and stops on exit. To rebuild the library after replacing recordings, use Tools > Tapasya > Chapter 1 > Integrate Hindi NPC Recordings. No runtime language selector has been added.

The camera smoothly focuses on the NPC and returns to the normal follow view on exit. Camera settings and scene assets are not rewritten.
