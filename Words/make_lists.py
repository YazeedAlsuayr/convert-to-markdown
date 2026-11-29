# Builds the two word lists for Vocabulary.cs.
#   english.txt : SCOWL up to the given size (english + american + british), lower case, letters only, 4+ letters, no names
#   medical.txt : 25,000 words from MeSH 2026: every word of the main headings first, then the most used words of
#                 the other names (entry terms), plus the app's older built-in list (British spellings) given as a file
import re, sys, os, collections
import xml.etree.ElementTree as ET

base, out, maxsize, oldfile = sys.argv[1], sys.argv[2], int(sys.argv[3]), sys.argv[4]
final = os.path.join(base, 'dl', 'scowl-2020.12.07', 'final')
word = re.compile(r'^[a-z]{4,}$')

eng = set()
for kind in ('english-words', 'american-words', 'british-words'):
    for size in [s for s in (10, 20, 35, 40, 50, 55, 60) if s <= maxsize]:
        p = os.path.join(final, f'{kind}.{size}')
        if not os.path.exists(p): continue
        for line in open(p, encoding='latin-1'):
            w = line.strip()
            if w[:1].isupper(): continue          # names of people and places
            w = w.lower()
            if word.match(w): eng.add(w)
print('english', len(eng))

def words_of(text):
    return {w.lower() for w in re.findall(r'[A-Za-z]+', text or '')
            if len(w) >= 4 and not (w.isupper() and len(w) <= 6)}   # skip short abbreviations like DNA, HIV

heading = collections.Counter()
other = collections.Counter()
with open(os.path.join(base, 'dl', 'desc2026.gz'), 'rb') as f:      # plain XML despite the name
    for ev, el in ET.iterparse(f, events=('end',)):
        if el.tag == 'DescriptorRecord':
            name = el.find('DescriptorName/String')
            for w in words_of(name.text if name is not None else ''): heading[w] += 1
            for s in el.iter('String'):
                for w in words_of(s.text): other[w] += 1
            el.clear()

old = {w for w in open(oldfile).read().split() if word.match(w)}
med = set(w for w in old)
med |= {w for w in heading if word.match(w)}
print('old', len(old), 'with headings', len(med))
for w, n in other.most_common():
    if len(med) >= 25000: break
    if word.match(w): med.add(w)
print('medical', len(med), 'last uses', n)
os.makedirs(out, exist_ok=True)
open(os.path.join(out, 'english.txt'), 'w', newline='\n').write('\n'.join(sorted(eng)) + '\n')
open(os.path.join(out, 'medical.txt'), 'w', newline='\n').write('\n'.join(sorted(med)) + '\n')
