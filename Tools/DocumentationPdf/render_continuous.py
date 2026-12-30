"""
Renders the combined documentation HTML to a PDF with a single page, as tall as its content.

Run with the Python interpreter that has WeasyPrint installed; build_documentation_pdf.py finds it.
Usage: render_continuous.py <combined.html> <output.pdf>

The HTML contains continuous.css, whose page height is the placeholder __PAGE_HEIGHT__. The page is first
laid out far taller than needed, to measure the content, and then rendered again at the exact height.
"""

import sys

from weasyprint import HTML

PLACEHOLDER = "__PAGE_HEIGHT__"
MEASURING_HEIGHT_MM = 100000
VERTICAL_MARGINS_MM = 30  # The top and bottom page margins of continuous.css together.
PX_TO_MM = 25.4 / 96


def render(html: str, base_url: str, height_mm: float):
	return HTML(string=html.replace(PLACEHOLDER, f"{height_mm:.1f}mm"), base_url=base_url).render()


def main() -> None:
	source, output = sys.argv[1], sys.argv[2]
	with open(source, encoding="utf-8") as file:
		html = file.read()
	if PLACEHOLDER not in html:
		sys.exit(f"{source} doesn't contain the {PLACEHOLDER} placeholder of continuous.css.")

	measured = render(html, source, MEASURING_HEIGHT_MM)
	if len(measured.pages) != 1:
		sys.exit(f"The content doesn't fit on a page of {MEASURING_HEIGHT_MM} mm. Raise MEASURING_HEIGHT_MM.")

	# The root box of the page holds all content. This uses WeasyPrint's layout internals, so check it
	# again after a WeasyPrint update.
	root = measured.pages[0]._page_box.children[0]
	height_mm = root.margin_height() * PX_TO_MM + VERTICAL_MARGINS_MM + 1

	document = render(html, source, height_mm)
	if len(document.pages) != 1:
		sys.exit(f"The content didn't fit on one page of {height_mm:.0f} mm.")
	document.write_pdf(output)
	print(f"One page of {height_mm / 1000:.1f} m.")


if __name__ == "__main__":
	main()
