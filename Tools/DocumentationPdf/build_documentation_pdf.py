#!/usr/bin/env python3
"""
Builds the toolkit's Documentation.pdf from the README and the pages in Docs/.

Requires Pandoc and WeasyPrint on the PATH (on macOS: brew install pandoc weasyprint).

Usage, from anywhere:
    python3 Tools/DocumentationPdf/build_documentation_pdf.py
    python3 Tools/DocumentationPdf/build_documentation_pdf.py --output ~/Desktop/Documentation.pdf
    python3 Tools/DocumentationPdf/build_documentation_pdf.py --html combined.html   # also keep the HTML
    python3 Tools/DocumentationPdf/build_documentation_pdf.py --continuous           # one long page, no page breaks

Each document is converted to HTML by Pandoc on its own, with links.lua making its anchors unique and
pointing its links into the combined document. The script then adds a cover page and a table of contents,
checks that every internal link has a target, and renders the result to PDF with WeasyPrint.
The build fails on a broken internal link or a missing image, so the PDF never ships with dead links.
"""

import argparse
import html
import json
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

TOOL_DIR = Path(__file__).resolve().parent
REPO_ROOT = TOOL_DIR.parent.parent
PACKAGE_DIR = REPO_ROOT / "Assets" / "Impossible Odds" / "Toolkit"

# The order of the documents in the PDF: the README first, then the features in the order the README lists them,
# then the advanced topics.
DOCUMENTS = [
	"README.md",
	"Docs/ArenaDemo.md",
	"Docs/CoreUtilities.md",
	"Docs/DependencyInjection.md",
	"Docs/Runnables.md",
	"Docs/StateMachines.md",
	"Docs/Json.md",
	"Docs/Xml.md",
	"Docs/Http.md",
	"Docs/PhotonWebRPC.md",
	"Docs/Addressables.md",
	"Docs/Serialization.md",
	"Docs/Weblink.md",
]

# The documents show a small 24 px logo. The PDF uses the package's large version of it instead, so that it stays sharp.
SMALL_LOGO = REPO_ROOT / "Docs" / "Images" / "ImpossibleOddsLogo.png"
LARGE_LOGO = PACKAGE_DIR / "Sprites" / "ImpossibleOddsLogo.png"

# Stripped from the first heading of a document for its entry in the table of contents.
TITLE_PREFIXES = ("Impossible Odds - ", "C# Toolkit - ")


def prefix_for(path: str) -> str:
	"""The prefix of a document's anchors. links.lua uses the same rule."""
	return Path(path).stem.lower()


def read_package() -> dict:
	with open(PACKAGE_DIR / "package.json", encoding="utf-8") as file:
		return json.load(file)


def repository_url(package: dict) -> str:
	"""The URL of the repository's files on GitHub, derived from the package's documentation URL."""
	documentation_url = package["documentationUrl"]
	return documentation_url[: documentation_url.rindex("/") + 1]


def require_tool(name: str) -> str:
	path = shutil.which(name)
	if path is None:
		sys.exit(f"{name} wasn't found on the PATH. Install it first, e.g. with: brew install pandoc weasyprint")
	return path


def convert(pandoc: str, document: str, repo_url: str) -> str:
	"""Converts one document to an HTML fragment."""
	command = [
		pandoc,
		str(REPO_ROOT / document),
		"--from", "gfm",
		"--to", "html5",
		"--wrap", "none",
		"--lua-filter", str(TOOL_DIR / "links.lua"),
		"--metadata", f"doc_prefix={prefix_for(document)}",
		"--metadata", f"doc_dir={str(Path(document).parent)}",
		"--metadata", f"doc_files={','.join(DOCUMENTS)}",
		"--metadata", f"repo_root={REPO_ROOT}",
		"--metadata", f"repo_url={repo_url}",
	]
	result = subprocess.run(command, capture_output=True, text=True)
	if result.returncode != 0:
		sys.exit(f"Pandoc failed on {document}:\n{result.stderr}")
	if result.stderr.strip():
		print(f"Pandoc warnings for {document}:\n{result.stderr.strip()}", file=sys.stderr)

	# Pandoc puts an empty link to itself on every line of code, which would make code blocks clickable in the PDF.
	fragment = re.sub(r'<a href="#cb\d+-\d+" aria-hidden="true" tabindex="-1"></a>', "", result.stdout)

	# Pandoc numbers code blocks and their lines per document (cb1, cb1-1, ...), so prefix those like the headings.
	prefix = prefix_for(document)
	return re.sub(r'(id="|href="#)(cb\d+(?:-\d+)?")', rf"\g<1>{prefix}-\g<2>", fragment)


def weasyprint_python(weasyprint: str) -> str:
	"""The Python interpreter WeasyPrint runs with, read from the first line of its command, for its Python API."""
	with open(weasyprint, encoding="utf-8", errors="replace") as file:
		first_line = file.readline().strip()
	if not first_line.startswith("#!"):
		sys.exit(f"Couldn't find the Python interpreter of {weasyprint}, which --continuous needs.")
	return first_line[2:].strip()


def plain_text(fragment: str) -> str:
	return html.unescape(re.sub(r"<[^>]+>", "", fragment)).strip()


def table_of_contents(sections: list) -> str:
	"""A table of contents with the first heading of each document and its second-level headings."""
	items = []
	for document, fragment in sections:
		headings = re.findall(r'<h([12]) id="([^"]+)"[^>]*>(.*?)</h\1>', fragment, re.S)
		children = []
		title = None
		for level, identifier, content in headings:
			text = plain_text(content)
			if level == "1" and title is None:
				title = text
				for prefix in TITLE_PREFIXES:
					if title.startswith(prefix):
						title = title[len(prefix):]
			elif level == "2":
				children.append(f'<li><a href="#{identifier}">{html.escape(text)}</a></li>')
		title = title or Path(document).stem
		if document == "README.md":
			title = "Introduction"
		sub_list = f'<ol>{"".join(children)}</ol>' if children else ""
		items.append(f'<li class="toc-document"><a href="#{prefix_for(document)}">{html.escape(title)}</a>{sub_list}</li>')
	return f'<nav class="toc"><h1 class="toc-title">Contents</h1><ol>{"".join(items)}</ol></nav>'


def cover(package: dict) -> str:
	return (
		'<section class="cover">'
		f'<img class="cover-logo" src="{LARGE_LOGO}" alt="Impossible Odds logo">'
		f'<p class="cover-title">{html.escape(package["displayName"])}</p>'
		'<p class="cover-subtitle">Documentation</p>'
		f'<p class="cover-version">Version {html.escape(package["version"])}</p>'
		'</section>'
	)


def check(combined: str) -> list:
	"""Every problem that would leave a dead link or a missing image in the PDF."""
	problems = []
	identifiers = set(re.findall(r'\sid="([^"]+)"', combined))
	for target in sorted(set(re.findall(r'href="#([^"]+)"', combined))):
		if html.unescape(target) not in identifiers and target not in identifiers:
			problems.append(f"Broken internal link: #{target}")
	for source in sorted(set(re.findall(r'<img[^>]+src="([^"]+)"', combined))):
		if not re.match(r"^[a-z]+:", source) and not Path(html.unescape(source)).exists():
			problems.append(f"Missing image: {source}")
	return problems


def main() -> None:
	parser = argparse.ArgumentParser(description="Builds the toolkit's Documentation.pdf.")
	parser.add_argument("--output", type=Path, default=PACKAGE_DIR / "Documentation.pdf", help="where to write the PDF (default: the package's Documentation.pdf)")
	parser.add_argument("--html", type=Path, help="also write the combined HTML here, to inspect it in a browser")
	parser.add_argument("--continuous", action="store_true", help="put everything on one long page, without page breaks")
	arguments = parser.parse_args()

	pandoc = require_tool("pandoc")
	weasyprint = require_tool("weasyprint")
	package = read_package()
	repo_url = repository_url(package)

	sections = [(document, convert(pandoc, document, repo_url)) for document in DOCUMENTS]
	body = "".join(f'<section class="document" id="{prefix_for(document)}">{fragment}</section>' for document, fragment in sections)
	body = body.replace(f'src="{SMALL_LOGO}"', f'src="{LARGE_LOGO}"')
	# Embedded rather than linked, so that render_continuous.py can fill in the page height.
	continuous_style = f'<style>{(TOOL_DIR / "continuous.css").read_text(encoding="utf-8")}</style>' if arguments.continuous else ""
	combined = (
		'<!DOCTYPE html><html lang="en"><head><meta charset="utf-8">'
		f'<title>{html.escape(package["displayName"])} - Documentation</title>'
		f'<meta name="author" content="{html.escape(package["author"]["name"])}">'
		f'<link rel="stylesheet" href="{TOOL_DIR / "documentation.css"}">'
		f'{continuous_style}'
		f'</head><body>{cover(package)}{table_of_contents(sections)}{body}</body></html>'
	)

	problems = check(combined)
	if problems:
		sys.exit("The documentation has problems, so no PDF was written:\n" + "\n".join(problems))

	if arguments.html:
		arguments.html.parent.mkdir(parents=True, exist_ok=True)
		arguments.html.write_text(combined, encoding="utf-8")

	with tempfile.TemporaryDirectory() as temp:
		html_path = Path(temp) / "Documentation.html"
		html_path.write_text(combined, encoding="utf-8")
		arguments.output.parent.mkdir(parents=True, exist_ok=True)
		if arguments.continuous:
			command = [weasyprint_python(weasyprint), str(TOOL_DIR / "render_continuous.py"), str(html_path), str(arguments.output)]
		else:
			command = [weasyprint, str(html_path), str(arguments.output)]
		result = subprocess.run(command, capture_output=True, text=True)
		if result.returncode != 0:
			sys.exit(f"WeasyPrint failed:\n{result.stderr}")
		if result.stderr.strip():
			print(f"WeasyPrint warnings:\n{result.stderr.strip()}", file=sys.stderr)
		if result.stdout.strip():
			print(result.stdout.strip())

	print(f"Wrote {arguments.output} ({len(DOCUMENTS)} documents).")


if __name__ == "__main__":
	main()
