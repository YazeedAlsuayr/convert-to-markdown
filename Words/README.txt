Word lists used to check handwriting readings (Vocabulary.cs). They are built into the app.

english.txt  (62,743 words) - is this a real English word? Only used to avoid needless "possible:" hints.
             From SCOWL (Spell Checker Oriented Word Lists) by Kevin Atkinson, sizes 10-50, English + American +
             British spellings, without names. http://wordlist.aspell.net/
             Copyright 2000-2018 by Kevin Atkinson. Permission to use, copy, modify, distribute and sell these word
             lists, the associated scripts, the output created from the scripts, and its documentation for any purpose
             is hereby granted without fee, provided that the above copyright notice appears in all copies and that
             both that copyright notice and this permission notice appear in supporting documentation. Kevin Atkinson
             makes no representations about the suitability of this array for any purpose. It is provided "as is"
             without express or implied warranty.

medical.txt  (25,000 words) - is this a real medical word? Only used to avoid needless hints (guesses come from the
             document's own words and the short list in Vocabulary.cs; guessing from all 25,000 gave wrong look-alikes).
             Every word of the MeSH 2026 main headings, the most used words of their other names, and
             extra-medical.txt (the app's older built-in list, with British spellings).
             Source: Medical Subject Headings (MeSH) 2026, U.S. National Library of Medicine (NLM).
             https://www.nlm.nih.gov/mesh/ - This list reflects MeSH 2026, not necessarily NLM's most current data.
             NLM does not endorse this app.

make_lists.py rebuilds both: py -3 make_lists.py <folder with dl\scowl-2020.12.07 and dl\desc2026.gz> <out> 50 extra-medical.txt
