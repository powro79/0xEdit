"""Generate the standalone privacy notice offline from the editor's resources."""
import json
import xml.etree.ElementTree as ET
from datetime import date
from html import escape as h
from pathlib import Path
from string import Template

BASE = Path(__file__).resolve().parent
ROOT = BASE.parent


def load(name):
    return json.loads((BASE / name).read_text(encoding="utf-8-sig"))


def render():
    product = load("product.json")
    policy = product["privacy"]
    effective = date.fromisoformat(policy["effective"]).isoformat()
    headings = load("policy-text.json")
    locales = {e.attrib["tag"]: e.attrib for e in ET.parse(ROOT / "localization/locales.xml").getroot()}
    reference = product["fallback"]
    articles, links = [], []
    for tag in [reference, *(t for t in locales if t != reference)]:
        entry = locales[tag]
        name, direction = h(entry["name"]), entry.get("dir", "ltr")
        text = load(f"locales/{tag}.json")
        labels = headings[tag]
        strings = ET.parse(ROOT / f"localization/strings/{tag}.resx")
        ui = {node.attrib["name"]: node.findtext("value") for node in strings.findall("data")}
        tokens = {}
        for key, path in policy["menuTokens"].items():
            value = " > ".join(ui[k].replace("{0}", product["name"]) for k in path)
            tokens[key] = f"<bdi><strong>{h(value)}</strong></bdi>"
        email = h(product["support"])
        tokens["support"] = f'<bdi><a href="mailto:{email}">{email}</a></bdi>'
        alias = ' id="en"' if tag == reference else ""
        title = h(text["site"]["privacy"])
        parts = [
            f'<article id="{tag}" lang="{tag}" dir="{direction}" data-language="{h(ui["Language.Menu"])}">',
            f'<h2{alias}>{title} <span>· <bdi>{name}</bdi></span></h2>',
            f'<p class="date">{h(labels["date"])} · <time datetime="{effective}" dir="ltr">{effective}</time></p>'
        ]
        for key in policy["blocks"]:
            if key == "editions":
                for edition, path in policy["editions"].items():
                    parts.append(f'<p dir="ltr">{h(edition)} · <code>{h(path)}</code></p>')
            elif key == "microsoft":
                parts.append(f'<a href="{h(policy[key])}">Microsoft · {title}</a>')
            else:
                if key in ("files", "preferences", "services"):
                    parts.append("<h3>" + h(labels[key]) + "</h3>")
                parts.append("<p>" + h(text["privacy"][key]).format_map(tokens) + "</p>")
        parts.append("<p>" + h(labels["hosting"]) + "</p></article>")
        articles.append("\n".join(parts))
        links.append(f'<a href="#{tag}" lang="{tag}" dir="auto">{name}</a>')
    return Template((BASE / "policy.html").read_text(encoding="utf-8")).substitute(
        reference=reference, publisher=h(product["publisher"]), store=product["microsoftStore"]["productId"],
        version=product["release"], links="\n".join(links), articles="\n".join(articles))


if __name__ == "__main__":
    out = ROOT / "bin/Publication/policy"
    out.mkdir(parents=True, exist_ok=True)
    (out / "index.html").write_bytes(render().encode("utf-8"))
    (out / "icon.png").write_bytes((BASE / "media/icon.png").read_bytes())
    print(out)
