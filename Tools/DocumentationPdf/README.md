# Documentation PDF

Builds `Assets/Impossible Odds/Toolkit/Documentation.pdf` from the repository's `README.md` and the pages in `Docs/`: a cover page, a table of contents with page numbers, and every document on its own pages, with PDF bookmarks and clickable links between the documents.

## Requirements

[Pandoc](https://pandoc.org) and [WeasyPrint](https://weasyprint.org), on macOS installed with:

```
brew install pandoc weasyprint
```

## Usage

```
python3 Tools/DocumentationPdf/build_documentation_pdf.py
```

This overwrites the package's `Documentation.pdf`. Options:

* `--output <path>` writes the PDF somewhere else, e.g. to review it first.
* `--html <path>` also writes the combined HTML, to inspect the layout in a browser.
* `--continuous` puts everything on one long page, without page breaks, running headers or page numbers, like Marked's continuous export. The page is about 30 m tall. That's more than the 200 inch (5 m) page size of the PDF specification, so some viewers may refuse or scale it. macOS Preview shows it; check other viewers before shipping it. The previous Marked export was a page of the same kind (34 m).

The build stops without writing a PDF when an internal link has no target or an image is missing, so it also works as a link check for the docs.

## Files

* `build_documentation_pdf.py` converts each document with Pandoc, adds the cover and the table of contents, checks the links and renders the PDF with WeasyPrint. The order of the documents is the `DOCUMENTS` list at its top: add a new page there.
* `links.lua` is a Pandoc filter that gives each document's anchors a unique prefix (`Json.md#setup` becomes `#json-setup`), points links between documents into the PDF, and points links to other repository files, such as `LICENSE.md`, to GitHub.
* `documentation.css` is the page layout: A4, running header, page numbers, code and table styling.
* `continuous.css` and `render_continuous.py` are used by `--continuous`: the stylesheet removes the page breaks, and the renderer lays the content out once to measure its height, then renders it on a single page of exactly that height with WeasyPrint's Python API.
