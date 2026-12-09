"""Number formatting and Turkish case suffixes for key result titles.

Templates carry {b} (baseline) and {g} (target) placeholders. In Turkish the
suffix after a number follows how the number is read aloud, so "%58'den" but
"%60'tan"; {b:abl} and {g:dat} produce those forms.
"""

import re

_TR_LAST_WORD_DIGIT = ["", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz"]
_TR_LAST_WORD_TENS = ["", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan"]
_BACK_VOWELS = set("aıou")
_FRONT_VOWELS = set("eiöü")
_VOICELESS = set("çfhkpsşt")


def _tr_last_word(value):
    """The last word of the number as read in Turkish."""
    text = format_number(value, "tr")
    if "," in text:
        decimals = text.split(",")[1].rstrip("0")
        if decimals:
            return _tr_last_word_int(int(decimals))
        text = text.split(",")[0]
    return _tr_last_word_int(int(text.replace(".", "")))


def _tr_last_word_int(n):
    if n == 0:
        return "sıfır"
    if n % 10:
        return _TR_LAST_WORD_DIGIT[n % 10]
    if n % 100:
        return _TR_LAST_WORD_TENS[(n % 100) // 10]
    if n % 1000:
        return "yüz"
    if n % 1_000_000:
        return "bin"
    return "milyon"


def _last_vowel(word):
    for ch in reversed(word):
        if ch in _BACK_VOWELS or ch in _FRONT_VOWELS:
            return ch
    return "e"


def tr_suffix(value, case):
    word = _tr_last_word(value)
    back = _last_vowel(word) in _BACK_VOWELS
    ends_vowel = word[-1] in _BACK_VOWELS or word[-1] in _FRONT_VOWELS
    if case == "dat":
        vowel = "a" if back else "e"
        return "'" + ("y" if ends_vowel else "") + vowel
    if case == "abl":
        consonant = "t" if word[-1] in _VOICELESS else "d"
        return "'" + consonant + ("an" if back else "en")
    if case == "loc":
        consonant = "t" if word[-1] in _VOICELESS else "d"
        return "'" + consonant + ("a" if back else "e")
    raise ValueError(case)


def format_number(value, lang, decimals=None):
    if decimals is None:
        decimals = 0 if float(value).is_integer() else 1
    text = f"{value:,.{decimals}f}"
    if lang == "tr":
        text = text.replace(",", "\0").replace(".", ",").replace("\0", ".")
    return text


_PLACEHOLDER = re.compile(r"\{(b|g)(?::(abl|dat|loc))?\}")


def render(template, baseline, target, lang, decimals):
    def repl(match):
        value = baseline if match.group(1) == "b" else target
        text = format_number(value, lang, decimals)
        if match.group(2):
            text += tr_suffix(value, match.group(2))
        return text

    return _PLACEHOLDER.sub(repl, template)
