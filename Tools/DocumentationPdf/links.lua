--[[
Pandoc filter for one document of the combined documentation PDF.

Every document is converted on its own, so the same heading ("Example", "Setup") appears in several of them.
This filter makes the anchors unique and points the links at the right place in the combined document:

* Heading ids get the document's prefix: "setup" in Json.md becomes "json-setup".
* A link to an anchor in the same document gets the same prefix.
* A link to another included document, e.g. "./Json.md#setup", becomes "#json-setup". Without an anchor, it
  points at the start of that document.
* A link to another file of the repository that isn't included, e.g. LICENSE.md, points at that file on GitHub.
* Images get an absolute path, so that they're found when the combined document is rendered.

Metadata set by build_documentation_pdf.py:
  doc_prefix   prefix of this document's anchors
  doc_dir      folder of this document, relative to the repository root ("." or "Docs")
  doc_files    the included documents, as repository-relative paths separated by commas
  repo_root    absolute path of the repository
  repo_url     URL of the repository's files on GitHub, ending with a slash
]]

local stringify = pandoc.utils.stringify

-- Turns "Docs/Json.md" into "json". The script uses the same rule for the ids of the document sections.
local function prefix_for(path)
	local name = pandoc.path.filename(path)
	return (name:gsub("%.md$", "")):lower()
end

local function is_external(target)
	return target:match("^%a[%w+.-]*:") ~= nil
end

local function normalize(path)
	-- pandoc.path.normalize keeps ".." segments, so resolve them here.
	local parts = {}
	for part in path:gmatch("[^/]+") do
		if part == ".." then
			table.remove(parts)
		elseif part ~= "." then
			table.insert(parts, part)
		end
	end
	return table.concat(parts, "/")
end

function Pandoc(doc)
	local prefix = stringify(doc.meta.doc_prefix)
	local doc_dir = stringify(doc.meta.doc_dir)
	local repo_root = stringify(doc.meta.repo_root)
	local repo_url = stringify(doc.meta.repo_url)

	local included = {}
	for path in stringify(doc.meta.doc_files):gmatch("[^,]+") do
		included[normalize(path)] = true
	end

	local function rewrite_link(link)
		local target = link.target
		if is_external(target) then
			return link
		end

		local path, anchor = target:match("^([^#]*)#?(.*)$")
		if path == "" then
			-- An anchor in this document.
			if anchor ~= "" then
				link.target = "#" .. prefix .. "-" .. anchor
			end
			return link
		end

		local repo_path = normalize(doc_dir .. "/" .. path)
		if included[repo_path] then
			local target_prefix = prefix_for(repo_path)
			if anchor ~= "" then
				link.target = "#" .. target_prefix .. "-" .. anchor
			else
				link.target = "#" .. target_prefix
			end
		else
			link.target = repo_url .. repo_path .. ((anchor ~= "") and ("#" .. anchor) or "")
		end
		return link
	end

	local function rewrite_image(image)
		if not is_external(image.src) then
			image.src = repo_root .. "/" .. normalize(doc_dir .. "/" .. image.src)
		end
		return image
	end

	local function rewrite_header(header)
		if header.identifier ~= "" then
			header.identifier = prefix .. "-" .. header.identifier
		end
		return header
	end

	return doc:walk({
		Header = rewrite_header,
		Link = rewrite_link,
		Image = rewrite_image,
	})
end
