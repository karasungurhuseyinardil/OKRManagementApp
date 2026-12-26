"""Builds the demo data set: four companies, their people and their OKRs.

    python tools/demo-data/generate.py

Writes OkrManagement.DataAccess/Seed/DemoData/demo-data.json (read by
DemoDataSeeder) and docs/demo-data.md (who is who). Deterministic: the same
code produces the same file, so a rerun only changes what was edited.

Progress is not decided here. Each key result someone works on directly gets a
profile (onTrack, atRisk, behind, completed, notStarted); the seeder turns it
into a figure against how much of the period has passed on the day it runs,
then rolls it up the cascade.
"""

import json
import random
import unicodedata
from pathlib import Path

from content import CURRENCIES, KINDS, UNITS
from orgs import COMPANIES, COUNTRY_NAME, NAMES
from textfmt import format_number, render

ROOT = Path(__file__).resolve().parents[2]
JSON_OUT = ROOT / "OkrManagement.DataAccess" / "Seed" / "DemoData" / "demo-data.json"
DOC_OUT = ROOT / "docs" / "demo-data.md"

PERIODS = ("previous", "current", "next")
COMPANY_OBJECTIVES_BY_PERIOD = {"previous": [0, 1, 2, 3], "current": [2, 3, 4, 5], "next": [4, 5, 6, 7]}
COMPANY_WEIGHTS = [30, 25, 25, 20]

PROFILES = {
    "previous": [("completed", 45), ("onTrack", 35), ("atRisk", 12), ("behind", 8)],
    "current": [("onTrack", 38), ("atRisk", 25), ("behind", 14), ("completed", 10), ("notStarted", 13)],
}
NEIGHBOUR = {"onTrack": "atRisk", "atRisk": "behind", "behind": "atRisk", "completed": "onTrack", "notStarted": "behind"}

TR_FOLD = str.maketrans({"ı": "i", "İ": "i", "ş": "s", "Ş": "s", "ğ": "g", "Ğ": "g", "ç": "c", "Ç": "c",
                         "ö": "o", "Ö": "o", "ü": "u", "Ü": "u", "ß": "ss"})

NOTE = {
    "tr": "Güncel değer: {cur} (başlangıç {base}, hedef {goal})",
    "en": "Current value: {cur} (baseline {base}, target {goal})",
}


def email_part(text):
    text = text.translate(TR_FOLD)
    text = unicodedata.normalize("NFKD", text).encode("ascii", "ignore").decode()
    return "".join(ch for ch in text.lower() if ch.isalnum())


def weights(n, total=100):
    base = total // n
    out = [base] * n
    out[0] += total - base * n
    return out


def pick_value(rng, bounds, decimals):
    lo, hi = bounds
    if decimals == 0:
        return rng.randint(int(lo), int(hi))
    return round(rng.uniform(lo, hi), decimals)


def weighted(rng, options):
    total = sum(w for _, w in options)
    roll = rng.uniform(0, total)
    for value, weight in options:
        roll -= weight
        if roll <= 0:
            return value
    return options[-1][0]


class Company:
    def __init__(self, spec, seed):
        self.spec = spec
        self.rng = random.Random(seed)
        self.people = []
        self.by_key = {}
        self.departments = []
        self.used_names = set()
        self.used_emails = set()
        self.lang_default = spec.get("objectives_language", "en" if spec["nat"] != "tr" else "tr")

    # --- people --------------------------------------------------------------

    def new_person(self, title, nat, manager, department, role, level):
        pool = NAMES[nat]
        while True:
            first = self.rng.choice(pool["first"])
            last = self.rng.choice(pool["last"])
            if (first, last) not in self.used_names:
                self.used_names.add((first, last))
                break

        local = f"{email_part(first)}.{email_part(last)}"
        email, n = f"{local}@{self.spec['domain']}", 2
        while email in self.used_emails:
            email, n = f"{local}{n}@{self.spec['domain']}", n + 1
        self.used_emails.add(email)

        # Senior people have been around longer.
        years_back = {0: (8, 18), 1: (5, 14), 2: (3, 10), 3: (2, 8)}.get(level, (0, 6))
        year = 2026 - self.rng.randint(*years_back)
        start = f"{year}-{self.rng.randint(1, 12):02d}-{self.rng.choice([1, 1, 15]):02d}"

        person = {
            "key": f"p{len(self.people) + 1}",
            "firstName": first,
            "lastName": last,
            "email": email,
            "nat": nat,
            "country": list(COUNTRY_NAME[nat]),
            "title": list(title),
            "departmentKey": department["key"] if department else None,
            "managerKey": manager["key"] if manager else None,
            "role": role,
            "level": level,
            "startDate": start,
            "kind": None,
            "reports": [],
        }
        self.people.append(person)
        self.by_key[person["key"]] = person
        if manager:
            manager["reports"].append(person)
        return person

    def build_unit(self, unit, manager, department, level, inherited_nat, head_nat=None):
        nat = head_nat or unit.get("nat") or inherited_nat
        person = self.new_person(unit["title"], nat, manager, department, "Manager", level)
        person["kind"] = unit["kind"]
        subtree_nat = unit.get("nat") or inherited_nat
        for report in unit["reports"]:
            if "reports" in report:
                self.build_unit(report, person, department, level + 1, subtree_nat)
            else:
                member = self.new_person(report["title"], report.get("nat") or subtree_nat, person, department, "User", level + 1)
                member["kind"] = unit["kind"]
        return person

    def build_org(self):
        spec = self.spec
        ceo = self.new_person(spec["ceo"], spec["nat"], None, None, "Manager", 0)
        ceo["kind"] = "ceo"
        for i, d in enumerate(spec["departments"]):
            department = {"key": f"d{i + 1}", "name": d["name"], "headKey": None}
            self.departments.append(department)
            head = self.build_unit(d["head"], ceo, department, 1, spec["nat"], head_nat=d.get("nat"))
            department["headKey"] = head["key"]
        # The chief executive sits in no department but belongs to the first in
        # the user list: keep them department-less, as in most companies.

        for person in self.people:
            person["lang"] = self.language_of(person)

    def language_of(self, person):
        spec = self.spec
        if spec["nat"] == "us":
            return "en"
        if spec.get("objectives_language") == "en":
            # Turkish colleagues set objectives together in Turkish. Anyone from
            # another country, or reporting to someone who is, writes in English,
            # as does the cluster head who sets the company's.
            manager = self.by_key.get(person["managerKey"])
            both_turkish = person["nat"] == "tr" and manager is not None and manager["nat"] == "tr"
            return "tr" if both_turkish else "en"
        return "tr"

    # --- OKRs ----------------------------------------------------------------

    def key_result(self, template, lang, weight, profile, key):
        currency = CURRENCIES[self.spec.get("currency", "TRY")]
        decimals = template["decimals"]
        base_range, goal_range = template["base"], template["goal"]
        if template["unit"] in ("money", "cur"):
            scale = currency["scale"]
            base_range = tuple(v * scale for v in base_range)
            goal_range = tuple(v * scale for v in goal_range)
            if scale != 1 and template["unit"] == "money":
                decimals = max(decimals, 1)
            unit_tr, unit_en = currency["units"][template["unit"]]
        else:
            unit_tr, unit_en = UNITS[template["unit"]]

        base = pick_value(self.rng, base_range, decimals)
        goal = pick_value(self.rng, goal_range, decimals)
        if base == goal:
            goal = base + (1 if goal >= base else -1)
        i = 0 if lang == "tr" else 1
        unit = unit_tr if lang == "tr" else unit_en
        note = NOTE[lang].format(
            cur=unit.replace("{x}", "{v}"),
            base=unit.replace("{x}", format_number(base, lang, decimals)),
            goal=unit.replace("{x}", format_number(goal, lang, decimals)),
        )
        return {
            "key": key,
            "title": render(template["title"][i], base, target=goal, lang=lang, decimals=decimals)
            .replace("{money}", currency["money"][i]).replace("{cur}", currency["cur"][i]),
            "weight": weight,
            "profile": profile,
            "note": note,
            "base": base,
            "goal": goal,
            "decimals": decimals,
            "lang": lang,
            "_template": template,
        }

    def objective_profile(self, period):
        if period == "next":
            return "notStarted"
        return weighted(self.rng, PROFILES[period])

    def leaf_profile(self, objective_profile, period):
        if period == "next" or objective_profile == "notStarted":
            return "notStarted"
        if period == "previous":
            return objective_profile if self.rng.random() < 0.8 else weighted(self.rng, PROFILES[period])
        return objective_profile if self.rng.random() < 0.7 else NEIGHBOUR[objective_profile]

    def build_period(self, period):
        spec = self.spec
        rng = self.rng
        counter = {"o": 0, "k": 0}

        def okey():
            counter["o"] += 1
            return f"{period[0]}o{counter['o']}"

        def kkey():
            counter["k"] += 1
            return f"{period[0]}k{counter['k']}"

        lang_c = 0 if self.lang_default == "tr" else 1
        company_objectives = []
        for slot, index in enumerate(COMPANY_OBJECTIVES_BY_PERIOD[period]):
            title_tr, title_en, kinds = spec["company_objectives"][index]
            company_objectives.append({
                "key": f"{period[0]}c{slot + 1}",
                "title": (title_tr, title_en)[lang_c],
                "weight": COMPANY_WEIGHTS[slot],
                "_kinds": kinds,
            })

        objectives = []

        def company_objective_for(kind, nth):
            matching = [c for c in company_objectives if kind in c["_kinds"]]
            pool = matching or company_objectives
            return pool[nth % len(pool)]["key"]

        def in_scope(person):
            # Earlier and later periods are planned by people who run teams;
            # individual contributors appear in the current one.
            return period == "current" or person["reports"]

        def delegates(person):
            return [r for r in person["reports"] if in_scope(r)]

        def build(person, own_titles, parent_kr=None, company_key=None):
            """Objectives for one person, then recursively for everyone they delegate to."""
            lang = person["lang"]
            li = 0 if lang == "tr" else 1
            kind = person["kind"] if person["kind"] in KINDS else "finance"
            templates = list(KINDS[kind]["krs"])
            rng.shuffle(templates)

            reports = delegates(person)
            # One delegated key result per report, up to four; more people than
            # that share key results, as teams do.
            # Taking on a key result from above means owning one's share of it:
            # it comes first, in one's own words and numbers.
            inherited = parent_kr["_template"] if parent_kr else None

            delegated_templates = []
            for report in reports[:4]:
                if inherited is not None and not delegated_templates and report["kind"] == person["kind"]:
                    delegated_templates.append(inherited)
                    continue
                report_kind = report["kind"] if report["kind"] in KINDS else kind
                choices = [t for t in KINDS[report_kind]["krs"] if t not in delegated_templates and t is not inherited]
                delegated_templates.append(rng.choice(choices))

            n_objectives = len(own_titles)
            person_objectives = []
            obj_weights = weights(n_objectives) if n_objectives > 1 else [100]
            if n_objectives == 2:
                obj_weights = [60, 40]

            growth = None
            if period == "current" and not person["reports"] and rng.random() < 0.35:
                growth = True
            elif period == "current" and person["reports"] and person["level"] >= 2 and rng.random() < 0.15:
                growth = True
            if growth:
                obj_weights = [70, 30] if n_objectives == 1 else [45, 30, 25]

            profile = self.objective_profile(period)
            leaf_pool = [t for t in templates if t not in delegated_templates and t is not inherited]
            if inherited is not None and inherited not in delegated_templates:
                leaf_pool.append(inherited)  # popped first

            for oi, title in enumerate(own_titles):
                objective = {
                    "key": okey(),
                    "ownerKey": person["key"],
                    "title": title[li],
                    "weight": obj_weights[oi],
                    "companyObjectiveKey": company_key if oi == 0 else (company_objective_for(kind, oi) if company_key else None),
                    "parentKrKey": parent_kr["key"] if (parent_kr and oi == 0) else None,
                    "cancelled": False,
                    "keyResults": [],
                }
                if parent_kr and oi > 0:
                    objective["companyObjectiveKey"] = None
                person_objectives.append(objective)

            # Delegated key results spread over the objectives, then each
            # objective topped up to two or three with ones the person runs.
            assignments = []
            for di, template in enumerate(delegated_templates):
                objective = person_objectives[di % n_objectives]
                k = self.key_result(template, lang, 0, None, kkey())
                objective["keyResults"].append(k)
                assignments.append(k)

            for objective in person_objectives:
                target = rng.choice([2, 3]) if not reports else 3
                while len(objective["keyResults"]) < target and leaf_pool:
                    template = leaf_pool.pop()
                    objective["keyResults"].append(
                        self.key_result(template, lang, 0, self.leaf_profile(profile, period), kkey()))
                for k, w in zip(objective["keyResults"], weights(len(objective["keyResults"]))):
                    k["weight"] = w

            if growth:
                g_templates = list(KINDS["growth"]["krs"])
                rng.shuffle(g_templates)
                g_profile = self.objective_profile(period)
                g = {
                    "key": okey(),
                    "ownerKey": person["key"],
                    "title": KINDS["growth"]["objectives"][0][li],
                    "weight": obj_weights[-1],
                    "companyObjectiveKey": None,
                    "parentKrKey": None,
                    "cancelled": False,
                    "keyResults": [],
                }
                count = 2
                for template, w in zip(g_templates[:count], weights(count)):
                    g["keyResults"].append(self.key_result(template, lang, w, self.leaf_profile(g_profile, period), kkey()))
                person_objectives.append(g)

            objectives.extend(person_objectives)

            for ri, report in enumerate(reports):
                taken = assignments[ri % len(assignments)]
                focus = taken["_template"]["focus"]
                build(report, [focus], parent_kr=taken)

        # The chief executive's own objective carries the first company objective.
        ceo = self.people[0]
        ceo_kinds = ("finance", "hr", ceo["reports"][0]["kind"])
        ceo_templates = [t for kind in ceo_kinds for t in KINDS[kind]["krs"][:2]]
        rng.shuffle(ceo_templates)
        li = 0 if ceo["lang"] == "tr" else 1
        ceo_objective = {
            "key": okey(),
            "ownerKey": ceo["key"],
            "title": company_objectives[0]["title"] if ceo["lang"] == self.lang_default else spec["company_objectives"][COMPANY_OBJECTIVES_BY_PERIOD[period][0]][li],
            "weight": 100,
            "companyObjectiveKey": company_objectives[0]["key"],
            "parentKrKey": None,
            "cancelled": False,
            "keyResults": [],
        }
        ceo_profile = self.objective_profile(period)
        for template, w in zip(ceo_templates[:3], weights(3)):
            ceo_objective["keyResults"].append(self.key_result(template, ceo["lang"], w, self.leaf_profile(ceo_profile, period), kkey()))
        objectives.append(ceo_objective)

        for nth, head in enumerate(ceo["reports"]):
            kind = head["kind"]
            titles = list(KINDS[kind]["objectives"][:2])
            if len(titles) == 1:
                other = next((r["kind"] for r in head["reports"] if r["kind"] != kind and r["kind"] in KINDS), None)
                if other:
                    titles.append(KINDS[other]["objectives"][0])
            build(head, titles, company_key=company_objective_for(kind, nth))

        # A few objectives dropped part-way, as real quarters have.
        if period == "current":
            growth_objectives = [o for o in objectives if o["title"] in KINDS["growth"]["objectives"][0]]
            for o in rng.sample(growth_objectives, min(2, len(growth_objectives))):
                o["cancelled"] = True

        for c in company_objectives:
            c.pop("_kinds")
        for o in objectives:
            for k in o["keyResults"]:
                k.pop("_template")
        return {"companyObjectives": company_objectives, "objectives": objectives}

    def to_json(self):
        periods = {period: self.build_period(period) for period in PERIODS}
        people = [{k: v for k, v in p.items() if k not in ("reports", "kind", "level")} for p in self.people]
        return {
            "name": self.spec["name"],
            "domain": self.spec["domain"],
            "departments": self.departments,
            "people": people,
            "periods": periods,
        }


def roster(companies, built):
    lines = [
        "# Demo data",
        "",
        "Four fictional organisations loaded by `DemoDataSeeder` when `Seed:DemoData` is `true`.",
        "Every person is made up; any likeness to a real employee is coincidence. Company names are",
        "used only to make the demo recognisable: the project is not affiliated with or endorsed by",
        "these companies, and their names and trademarks belong to their owners.",
        "",
        "- Every account signs in with the password in `Seed:DemoPassword`.",
        "- E-mail addresses are on `.test` domains, which never receive mail, so no invitation or",
        "  reset e-mail can reach a real person.",
        "- Positions are listed here only: the user record has no title field.",
        "- Each company sees only its own people and OKRs. The administrator account sees all of",
        "  them and can narrow the view with the company picker.",
        "",
        "Regenerate with `python tools/demo-data/generate.py`.",
        "",
    ]
    for spec, company in zip(companies, built):
        people = {p["key"]: p for p in company["people"]}
        departments = {d["key"]: d["name"] for d in company["departments"]}
        children = {}
        for p in company["people"]:
            children.setdefault(p["managerKey"], []).append(p)

        current = company["periods"]["current"]
        lines += [f"## {company['name']}", "",
                  f"{len(company['people'])} people, {len(company['departments'])} departments, "
                  f"{len(current['objectives'])} objectives this period.", "",
                  "| Department | Head |", "|---|---|"]
        for d in company["departments"]:
            head = people[d["headKey"]]
            lines.append(f"| {d['name']} | {head['firstName']} {head['lastName']} |")
        lines += ["", "### Org chart", ""]

        def walk(person, depth):
            role = " (Manager role)" if person["role"] == "Manager" else ""
            dept = f", {departments[person['departmentKey']]}" if person["departmentKey"] else ""
            country = "" if person["nat"] == spec["nat"] else f", {person['country'][1]}"
            lines.append(f"{'  ' * depth}- **{person['firstName']} {person['lastName']}**: {person['title'][1]}"
                         f" / {person['title'][0]}{dept}{country}, `{person['email']}`{role}, OKRs in {person['lang'].upper()}")
            for child in children.get(person["key"], []):
                walk(child, depth + 1)

        walk(children[None][0], 0)
        lines.append("")
    return "\n".join(lines)


def main():
    built = []
    for i, spec in enumerate(COMPANIES):
        company = Company(spec, seed=1000 + i)
        company.build_org()
        built.append(company.to_json())

    JSON_OUT.parent.mkdir(parents=True, exist_ok=True)
    JSON_OUT.write_text(json.dumps({"version": 1, "companies": built}, ensure_ascii=False, indent=1), encoding="utf-8")
    DOC_OUT.parent.mkdir(parents=True, exist_ok=True)
    DOC_OUT.write_text(roster(COMPANIES, built), encoding="utf-8")

    for company in built:
        o = sum(len(p["objectives"]) for p in company["periods"].values())
        k = sum(len(x["keyResults"]) for p in company["periods"].values() for x in p["objectives"])
        print(f"{company['name']}: {len(company['people'])} people, {o} objectives, {k} key results")


if __name__ == "__main__":
    main()
