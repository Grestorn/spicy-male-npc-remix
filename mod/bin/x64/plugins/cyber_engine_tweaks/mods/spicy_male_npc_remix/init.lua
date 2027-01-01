-- Spicy Male NPC Remix: mode selection and report for BodyTweaks.reds.
local SYSTEM = 'SpicyMaleNpcRemix.BodyTweaksBridge'
local REPORT_SECONDS = 10
-- How many of 100 men are changed in which way, in the order of SetShares in BodyTweaks.reds. It does not get the last one, which is the
-- rest: together they are always 100.
local SHARES = { 'Topless, own pants', 'Topless, sexy pants', 'Naked', 'Unaltered' }
local SEXY, NAKED, UNALTERED = 2, 3, 4
-- Nobody is naked until the user wants it.
local shares = { 50, 50, 0, 0 }
-- While a slider is held: its index, and the shares from before.
local dragged = nil
-- Defined further down.
local saveShares

-- Trousers and shorts of the game, made for V. Each man gets one of the ticked categories, then one of its colours.
-- id: for the settings file, stays the same when a label changes. The labels describe the cut, because the colours change the material.
-- In each piece: the file, the parts of the body that are completely inside (as bits: 8 hips,
-- 16 thighs, 32 knees), the file for big men if there is one, and the colours. A colour can be
-- { name, parts of the mesh to show }. Then the names of V's items: how they begin, and the rest for each colour. Checked against the meshes: hiding more leaves holes at the hem.
local LEGS, CASUAL = 'base\\characters\\garment\\player_equipment\\legs\\', 'base\\characters\\garment\\citizen_casual\\legs\\'
local GARMENTS = {
	{ id = 'shorts', label = 'Hot pants', pieces = {
		-- Shorts_01
		{ LEGS .. 'l1_054_shorts__latino\\l1_054_pma_shorts__latino.mesh', 0, CASUAL .. 'l1_054_shorts__latino\\l1_054_mb_shorts__latino.mesh',
			{ 'default', { 'leo', 31 }, 'rich', { 'gold', 25 }, 'latex_pink' },
			'Shorts_01', { 'basic_01', 'old_01', 'old_02', 'old_03', 'rich_01' } },
		-- Shorts_02
		{ LEGS .. 'l1_013_shorts__small\\l1_013_pma_shorts__small.mesh', 0, nil, { 'default', 'yellow', 'red', 'mil', 'gold', 'leo' },
			'Shorts_02', { 'basic_01', 'basic_02', 'old_01', 'old_02', 'rich_01', 'rich_02' } } } },
	{ id = 'boxer', label = 'Long shorts', pieces = {
		-- Shorts_03
		{ LEGS .. 'l1_008_shorts__long\\l1_008_pma_shorts__long.mesh', 8, CASUAL .. 'l1_008_shorts__long\\l1_008_mb_shorts__long.mesh',
			{ 'black', 'blueish', 'red', 'white', 'green' },
			'Shorts_03', { 'basic_01', 'basic_02', 'basic_03', 'old_01', 'rich_01' } },
		-- Shorts_04
		{ LEGS .. 'l1_069_shorts__torn_shorts\\l1_069_pma_shorts__torn_shorts.mesh', 8, nil, { 'blue', 'default', 'moro', 'orange_blue_pattern' },
			'Shorts_04', { 'old_01', 'old_02', 'old_03', 'old_04' } } } },
	{ id = 'baggies', label = 'Cargo shorts', pieces = {
		-- Shorts_05: long trousers without the parts for the lower legs. The version for big men cannot be shortened.
		{ LEGS .. 'l1_021_pants__cargo_computer\\l1_021_pma_pants__cargo_computer.mesh', 8, nil, { { 'denim_moro_dirt', 636 }, { 'denim_pink_pattern', 1148 },
			{ 'leather_yellow_pattern', 1148 }, { 'denim_orange_pattern', 636 }, { 'denim_blue_orange', 1148 } },
			'Shorts_05', { 'old_01', 'old_02', 'old_03', 'old_04', 'old_05' } } } },
	{ id = 'skinnypants', label = 'Skinny pants', pieces = {
		-- Pants_01
		{ LEGS .. 'l1_012_pants__jeans_tight\\l1_012_pma_pants__jeans_tight.mesh', 56, CASUAL .. 'l1_012_pants__jeans_tight\\l1_012_mb_pants__jeans_tight.mesh',
			{ 'leather', 'flames_blue_pink', 'red_dirt', 'leopard', 'camo_dirty', 'jeans_dirty', 'black_red_roses', 'leather_green', 'cyberwar' },
			'Pants_01', { 'basic_01', 'basic_02', 'basic_03', 'old_01', 'old_02', 'old_03', 'rich_01', 'rich_02', 'rich_03' } } } },
	{ id = 'tightpants', label = 'Joggers', pieces = {
		-- Pants_02
		{ LEGS .. 'l1_034_pants__scavenger\\l1_034_pma_pants__scavenger.mesh', 24, nil,
			{ 'red_punk', 'purple_TC', 'black_toxic', 'wool_dirt', 'wool_black', 'jeans', 'gold_chequer', 'camo_rich', 'blue_dragon' },
			'Pants_02', { 'basic_01', 'basic_02', 'basic_03', 'old_01', 'old_02', 'old_03', 'rich_01', 'rich_02', 'rich_03' } } } },
	{ id = 'skinnyjeans', label = 'Slim pants', pieces = {
		-- Pants_03
		{ LEGS .. 'l1_062_pants__jeans\\l1_062_pma_pants__jeans.mesh', 56, nil,
			{ 'black_punk', 'yellow_animals', 'pink_moxes', 'yellow', 'denim_jeans', 'red_punk', 'silk_gold', 'black_scales', 'rich_rebel' },
			'Pants_03', { 'basic_01', 'basic_02', 'basic_03', 'old_01', 'old_02', 'old_03', 'rich_01', 'rich_02', 'rich_03' } } } },
	{ id = 'tightjeans', label = 'Cargo pants', pieces = {
		-- Pants_04
		{ LEGS .. 'l1_065_pants__pockets\\l1_065_pma_pants__pockets.mesh', 56, nil, { 'blue_geisha', 'orange', 'blue_yellow', 'black_red_samurai', 'jeans_rugged',
			'camo_pixel', 'military_dirty', 'navy_beige_roses', 'silver_shiny', 'denim_camo_aqua' },
			'Pants_04', { 'basic_01', 'basic_02', 'basic_03', 'basic_04', 'old_01', 'old_02', 'old_03', 'rich_01', 'rich_02', 'rich_03' } } } },
	{ id = 'skinnyleather', label = 'Biker pants', pieces = {
		-- Pants_05
		{ LEGS .. 'l1_025_pants__leather\\l1_025_pma_pants__leather.mesh', 56, 'base\\characters\\garment\\gang_maelstrom\\legs\\l1_025_pants__leather\\l1_025_mb_pants__leather.mesh',
			{ 'green_militech', 'orange_kangtao', 'camo', 'maelstrom', 'yellow_wasp', 'blue_tc' },
			'Pants_05', { 'basic_01', 'basic_02', 'old_01', 'old_02', 'rich_01', 'rich_02' } } } },
	{ id = 'tightleather', label = 'Straight pants', pieces = {
		-- Pants_06
		{ LEGS .. 'l1_061_pants__chaps_farmer\\l1_061_pma_pants__chaps_farmer.mesh', 56, nil,
			{ 'moro_flag', 'black_violet_roses', 'leather_old', 'moro_black', 'red', 'black_gray_bronze', 'aquamarine_baige' },
			'Pants_06', { 'basic_01', 'basic_02', 'old_01', 'old_02', 'old_03', 'rich_01', 'rich_02' } } } },
}
-- Only what is switched off is remembered, so that categories a later version adds are on.
-- At first only the tighter ones are on.
-- Pants that the scan found in the user's mods: categories like those above, but a piece also has bulge (true, false, or nil if it
-- comes in one form only), open (its fly is open, so the man shows his penis: such pants are marked NSFW and off at first) and
-- fits (body, path of the version for it). The rest is on until the user switches it off.
local modGarments = {}
local withBulge = true
-- Pants with an open fly are the other way round: off until the user switches them on, which garmentsOn remembers.
local garmentsOn = {}
local garmentsOff, barefoot = { boxer = true, baggies = true, tightjeans = true, skinnyleather = true, tightleather = true }, false

local function allGarments()
	local all = {}
	for _, list in ipairs({ GARMENTS, modGarments }) do
		for _, category in ipairs(list) do all[#all + 1] = category end
	end
	return all
end

local function isGarmentOn(category)
	if category.nsfw then return garmentsOn[category.id] == true end
	return not garmentsOff[category.id]
end

local function setGarment(category, on)
	if category.nsfw then garmentsOn[category.id] = on or nil else garmentsOff[category.id] = not on or nil end
end

-- Shown for a few seconds, also without the overlay.
local message = nil

local function showMessage(text)
	message = { text = text, left = 6 }
end

local version = 'unknown'

local function readVersion()
	local file = io.open('CHANGELOG.md', 'r')
	if not file then return end
	for line in file:lines() do
		local found = line:match('^## ([%d.]+)')
		if found then version = found break end
	end
	file:close()
end
local overlayOpen, sinceReport, lastReport = false, 0, nil
-- Set by every change that men who are already there do not show yet.
local isDirty = false

-- False in the main menu, which has a player as well. Only for hints: another mod notes that on one PC the game said "main menu" all
-- the time, so nothing may be locked because of it.
local function isInGame()
	if not Game.GetPlayer() then return false end
	local ok, isMainMenu = pcall(function() return Game.GetSystemRequestsHandler():IsPreGame() end)
	return not (ok and isMainMenu)
end

local function getBridge()
	local container = Game.GetScriptableSystemsContainer()
	return container and container:Get(SYSTEM)
end

-- Off unless the user wants to help with a problem: report.txt and history.txt.
local isLogging = false

local function saveReport()
	if not isLogging then return end
	local bridge = getBridge()
	if not bridge then return end
	local text = table.concat(bridge:Report(), '\n') .. '\n'
	if text == lastReport then return end
	local file = io.open('report.txt', 'w')
	if not file then
		print('Spicy Male NPC Remix: cannot write report.txt')
		return
	end
	file:write(text)
	file:close()
	lastReport = text
end

-- Lets a screenshot be matched to the setting it shows. A setting is visible only after the next load.
local function logChoice(text)
	if not isLogging then return end
	local file = io.open('history.txt', 'a')
	if not file then return end
	file:write(os.date('%Y-%m-%d %H:%M:%S'), '  selected: ', text, '\n')
	file:close()
end

-- Once per start: a long history keeps its newest entries.
local MOST_HISTORY, KEPT_HISTORY = 500000, 250000

local function trimHistory()
	local file = io.open('history.txt', 'r')
	if not file then return end
	local newest = nil
	if file:seek('end') > MOST_HISTORY then
		file:seek('end', -KEPT_HISTORY)
		-- The first line is cut somewhere.
		file:read('*l')
		newest = file:read('*a')
	end
	file:close()
	if not newest or newest == '' then return end
	file = io.open('history.txt', 'w')
	if not file then return end
	file:write(newest)
	file:close()
end

-- What the scan found, in the order the script gets it. name, average and big (whether it fits them), lines (for the script).
-- group and label: where the menu lists it. skin: what the choice of pubic hair is remembered by.
local bodies = {}
-- What was found but taken out of the archive again to save space. Only names, for the menu: it cannot be used.
-- hidden: models that are in the archive but not in the menu.
local removed = { bodies = {}, models = {}, pants = {}, hidden = {} }
local OWN_SKIN, GAME_BODY = 'Own skin', "The game's body with another skin"
-- Genital meshes that the scan copied: name, path, vertices, size. A model is used erect OR flaccid, never
-- both; a model with neither ticked is not used at all. The game's own meshes can only ever be flaccid.
local genitals = {}
local GENITAL_MODES = { 'None', 'Mixed', 'Erect', 'Flaccid' }
-- Checked in the game by eye on 2026-12-29 and 2026-12-30. 'off' is not recommended. The ID comes from the shape, so it is the same on every PC. After it the
-- variant, if the model has several.
local RECOMMENDED = {
	['62fae00e534b9e78'] = 'flaccid', ['57598401e672aa10'] = 'flaccid', ['afa044e601b1e8f9'] = 'flaccid', ['1fda988e270be0b6'] = 'flaccid',
	['ea0ad601d10a3f19'] = 'flaccid', ['db93065dd929403c'] = 'flaccid',
	-- GYMFIEND VTK
	['291a00bfdf94d51e'] = 'flaccid',
	-- Appearance Menu Mod
	['5aed22d2d6a62a00'] = 'flaccid', ['04d20314a5a26afa'] = 'flaccid',
	-- Wrong colours.
	['b1d8224cee240b6a'] = 'off', ['c8657b9a7426cfa9'] = 'off', ['21db76b714a79878'] = 'off', ['1dad48f8c3a904d0'] = 'off',
	['b8276345d32d5911'] = 'erect', ['5c05bafcc004753e'] = 'flaccid', ['645eb31abd7237ba'] = 'flaccid', ['fd819e553f096c04'] = 'flaccid',
	-- Bag of Dicks: regular, large, extra large
	['bf13edcb7d1ecc09|1'] = 'erect', ['bf13edcb7d1ecc09|2'] = 'erect', ['bf13edcb7d1ecc09|4'] = 'erect', ['bf13edcb7d1ecc09|8'] = 'erect',
	['c2317773364de735|1'] = 'erect', ['c2317773364de735|2'] = 'erect', ['c2317773364de735|4'] = 'erect', ['c2317773364de735|8'] = 'erect',
	['ae4a5d8aaca1393d|1'] = 'erect', ['ae4a5d8aaca1393d|2'] = 'erect', ['ae4a5d8aaca1393d|4'] = 'erect', ['ae4a5d8aaca1393d|8'] = 'erect',
	-- Lizzie's Braindances
	['099ffa895d34eade'] = 'flaccid',
	-- MascV Gens
	['d7dcc34d84c52122'] = 'flaccid', ['491ae1d3ce36f519'] = 'flaccid',
	-- Cock Cage For V, Rubber Cocksheath
	['57accd65dc0521f5'] = 'flaccid', ['7afa3c2f5d3c6566'] = 'flaccid', ['c9691615c7052764'] = 'flaccid',
	['4f5b3e96a0991081'] = 'erect',
	-- Naughty Wishes: soft, then the others, normal and smaller
	['9277ac7c8bc113c5'] = 'flaccid', ['1e9e89cf765260f0'] = 'flaccid',
	['eb49b6c1f0309965'] = 'erect', ['77d3f4479bbecf51'] = 'erect', ['2ef35aea6382a173'] = 'erect', ['397f66e169e486fe'] = 'erect', ['57750829f12b1b52'] = 'erect',
	['6af7d2028491de80'] = 'erect', ['7d79619c1347b71b'] = 'erect', ['dbcb5329571f4fc7'] = 'erect', ['cfd614016e1b79b9'] = 'erect', ['5bff00966f06b32b'] = 'erect',
	-- Morning and Night: they end at the skin with a hard edge, which does not look natural.
	['51039db2343ded45'] = 'off', ['a9408e2eae6f2f54'] = 'off', ['3efcc5e92176158c'] = 'off', ['9fef4330fe94ec9a'] = 'off', ['281dd3c25864537c'] = 'off',
	['3f08540b8013ce24'] = 'off', ['519cd416ef9f108d'] = 'off', ['272c0bdb0f6986f9'] = 'off', ['9958f7ed73176e83'] = 'off', ['ae10aef267467f95'] = 'off',
	-- Clouds nude patch
	['218b727baaeff9cc'] = 'erect',
}
local genitalMode = 3
-- Test of the jiggle: on as soon as the scan has copied the game's dangle skeleton. A scan older than this
-- version has no such files, and then the switch does nothing.
local jiggle = true
local genitalChoice = {}
local genitalTouched = false
-- Models that were in the list before, by key, so that those a later scan adds can get their default.
local knownModels = {}
-- The same for bodies and skins, by name.
local knownBodies = {}
-- The order in the menu, as indexes of genitals: those of one source together.
local modelOrder = {}
-- Pubic hair that the scan fitted: { body path, how its file names begin }. The shapes are skins of the game's mesh.
local pubicFits = {}
local PUBIC_MODES = { 'None', 'Some men', 'All men' }
local PUBIC_SHAPES = { { 'bush', 'Bush' }, { 'landing_strip', 'Landing strip' }, { 'chaplin', 'Chaplin' }, { 'heart', 'Heart' }, { 'lighting_bolt', 'Lightning bolt' } }
local pubicMode = 1
local pubicShapes = { bush = true, landing_strip = true, chaplin = true, heart = true, lighting_bolt = true }
-- Skins that always have it, by name: true or false once the user has decided, else the default. '' is the game's own skin.
-- The own skin of a body goes by the name of the body.
local hairySkins = {}
-- Skins with a hairy chest, checked in the game by eye on 2026-12-29. They count on any body.
local HAIRY_SKINS = {
	['2b) Male Skin textures 8k-4k'] = true,
	['UV MascV 4K Skin type1'] = true, ['UV MascV 4K Skin type1 no abs'] = true,
	['UV MascV 4k Skin type2'] = true, ['UV MascV 4k Skin type2 no abs'] = true,
	['UV MascV 4k Skin type3'] = true, ['UV MascV 4k Skin type3 no abs'] = true,
}

local function skinOf(name) return name:match('^.- %+ (.*)$') or name end

local function isHairy(skin)
	if hairySkins[skin] ~= nil then return hairySkins[skin] end
	-- "Name (2)" is another version of the same skin, numbered by the scan.
	return HAIRY_SKINS[skin] or HAIRY_SKINS[(skin:gsub(' %(%d+%)$', ''))] or false
end

-- The meshes the game itself ships are only ever flaccid, so they are never offered as erect.
local function isTheGameOwn(found)
	return found.name:lower():sub(1, 14) == "the game's own"
end
-- The choices, kept between game starts. The name '' is the game's own body.
local chosen = { average = {}, big = {} }

-- 'erect', 'flaccid' or 'off'. Nil for models nobody has checked.
local function recommended(found)
	local id = found.key:gsub('^.*\\', ''):gsub('%.mesh', '')
	return RECOMMENDED[id] or (isTheGameOwn(found) and 'flaccid') or nil
end

local function readBodies()
	local file = io.open('bodies.txt', 'r')
	if not file then return end
	for line in file:lines() do
		local fields = {}
		for field in (line:gsub('\r$', '') .. '\t'):gmatch('([^\t]*)\t') do fields[#fields + 1] = field end
		local body = bodies[#bodies]
		if fields[1] == 'X' then
			if fields[2] == 'B' then removed.bodies[#removed.bodies + 1] = { name = fields[3], average = true, big = false } end
			if fields[2] == 'S' then removed.bodies[#removed.bodies + 1] = { name = fields[3], average = fields[4] == '1', big = fields[5] == '1' } end
			if fields[2] == 'G' then removed.models[#removed.models + 1] = { name = fields[3] } end
			if fields[2] == 'W' then removed.pants[#removed.pants + 1] = { name = fields[4] } end
		elseif fields[1] == 'G' then
			-- tone: the only one it has. part: which variant in the file, 0 for the whole file. key: what the settings remember.
			local part = tonumber(fields[8]) or 0
			genitals[#genitals + 1] = { name = fields[2], path = fields[3], vertices = tonumber(fields[4]) or 0, size = fields[5] or '', fewTones = fields[6] == '1',
				-- direct: a path of the mod itself, for a model that cannot be copied. dangle: the copy that keeps the joints.
				direct = fields[9] or '', tone = fields[7] or '', part = part, dangle = fields[10] or '',
				-- colours: its skins for the six plain tones, if it calls them something else.
				colours = fields[11] or '',
				key = part > 0 and fields[3] .. '|' .. part or fields[3] }
			-- The game's own models with a single skin tone look wrong on everyone. Filtered here, so that it needs no new scan.
			if isTheGameOwn(genitals[#genitals]) and genitals[#genitals].fewTones then
				removed.hidden[#removed.hidden + 1] = fields[3]
				genitals[#genitals] = nil
			end
		elseif fields[1] == 'W' and fields[7] then
			local category
			for _, known in ipairs(modGarments) do if known.id == fields[2] then category = known end end
			if not category then
				category = { id = fields[2], label = fields[3], pieces = {} }
				modGarments[#modGarments + 1] = category
			end
			local colours = {}
			for colour in fields[7]:gmatch('[^,]+') do colours[#colours + 1] = colour end
			local bulge = nil
			if fields[6] ~= '' then bulge = fields[6] == '1' end
			local open = fields[8] == '1'
			category.pieces[#category.pieces + 1] = { fields[5], 0, nil, colours, fields[4], isFromMod = true, bulge = bulge, open = open, fits = {} }
			-- Pants with an open fly: the man keeps his share, but shows his penis. NSFW, so off at first.
			if open then category.nsfw = true end
		elseif fields[1] == 'V' and fields[4] then
			for _, category in ipairs(modGarments) do
				for _, piece in ipairs(category.pieces) do
					if piece[1] == fields[2] then piece.fits[#piece.fits + 1] = { fields[3], fields[4] } end
				end
			end
		elseif fields[1] == 'K' then
			-- A copy the scan fitted to one of the two big bodies: the model, the body, the copy and its jiggle copy.
			for _, found in ipairs(genitals) do
				if found.path == fields[2] then
					local which = fields[3]:find('mb_boxer') and 2 or 1
					found.big = found.big or { '', '' }
					found.big[which] = fields[4]
					found.bigDangle = found.bigDangle or { '', '' }
					found.bigDangle[which] = fields[5] or ''
					-- No break: the variants of one file are separate models with the same path.
				end
			end
		elseif fields[1] == 'H' then
			pubicFits[#pubicFits + 1] = { fields[2], fields[3] }
		elseif fields[1] == 'B' or fields[1] == 'S' then
			local group, label = fields[2]:match('^(.-) %+ (.*)$')
			if fields[1] == 'S' then group, label = GAME_BODY, fields[2] end
			bodies[#bodies + 1] = { name = fields[2], group = group or fields[2], label = label or OWN_SKIN, skin = label or fields[2],
				average = false, big = false, lines = {} }
		elseif body then
			body.lines[#body.lines + 1] = fields
			if fields[1] == 'P' then body.average = true end
			if fields[1] == 'R' then body[fields[4] == '1' and 'big' or 'average'] = true end
		end
	end
	file:close()
end

-- "Mod / Model (variant)" becomes a source and a label below it. Without either, the model stands alone.
local function sortModels()
	local sources, bySource, labels = {}, {}, {}
	for index, found in ipairs(genitals) do
		found.source, found.label = found.name:match('^(.-) / (.+)$')
		if not found.source then found.source, found.label = found.name:match('^(.-) %((.+)%)$') end
		if not found.source then found.source, found.label = found.name, found.size .. ' cm' end
		if isTheGameOwn(found) then found.source = "The game's own" end
		if not bySource[found.source] then
			bySource[found.source] = {}
			sources[#sources + 1] = found.source
		end
		table.insert(bySource[found.source], index)
		local id = found.source .. '|' .. found.label
		labels[id] = (labels[id] or 0) + 1
	end
	modelOrder = {}
	local numbers = {}
	for _, source in ipairs(sources) do
		for _, index in ipairs(bySource[source]) do
			local found = genitals[index]
			found.isAlone = #bySource[source] == 1
			local id = source .. '|' .. found.label
			if labels[id] > 1 then
				numbers[id] = (numbers[id] or 0) + 1
				found.label = found.label .. ' (' .. numbers[id] .. ')'
			end
			modelOrder[#modelOrder + 1] = index
		end
	end
end

-- Saved outfits by look: what the script said the man got, in the order of KeepOutfit and KeepGarment. Kept between game starts.
local kept = {}

-- The bodies and models have to be there already.
local function sendOutfits(bridge)
	bridge:ClearOutfits()
	for look, outfit in pairs(kept) do
		bridge:KeepOutfit(CName.new(look), tonumber(outfit[1]) or 0, outfit[2], outfit[3], tonumber(outfit[4]) or 0, outfit[5], outfit[6] == '1')
		if outfit[7] then bridge:KeepGarment(outfit[7], outfit[8], tonumber(outfit[9]) or 0, tonumber(outfit[10]) or 0, outfit[11] == '1', outfit[12] == '1') end
	end
end

-- After the bodies, the choice of them and the models: the script loads the files these need.
local function sendPubicHair(bridge)
	sendOutfits(bridge)
	bridge:ClearPubicHair()
	for _, fit in ipairs(pubicFits) do bridge:AddPubicFit(fit[1], fit[2]) end
	for _, shape in ipairs(PUBIC_SHAPES) do
		if pubicShapes[shape[1]] then bridge:AddPubicShape(shape[1]) end
	end
	bridge:SetHairy(-1, isHairy(''))
	for index, body in ipairs(bodies) do
		if isHairy(body.skin) then bridge:SetHairy(index - 1, true) end
	end
	bridge:SetPubicMode(pubicMode)
end

local function sendGenitals(bridge)
	bridge:ClearGenitals()
	bridge:SetJiggle(jiggle)
	for index, found in ipairs(genitals) do
		bridge:AddGenital(found.direct ~= '' and found.direct or found.path, found.vertices, found.part, found.tone, found.path:match('[^\\]+$'), found.dangle or '',
			(found.big or { '', '' })[1], (found.big or { '', '' })[2], (found.bigDangle or { '', '' })[1], (found.bigDangle or { '', '' })[2])
		for skin in found.colours:gmatch('[^,]+') do bridge:AddGenitalSkin(index - 1, skin) end
		local kind = genitalChoice[found.key]
		if kind then bridge:MarkGenital(index - 1, kind) end
	end
	bridge:SetGenitalMode(genitalMode)
end

local function sendBodies(bridge)
	bridge:ClearBodies()
	sendGenitals(bridge)
	for _, body in ipairs(bodies) do
		bridge:AddBody(body.name)
		for _, fields in ipairs(body.lines) do
			if fields[1] == 'P' then
				bridge:AddMesh(fields[2])
			elseif fields[1] == 'C' then
				bridge:AddMeshPart(tonumber(fields[2]), tonumber(fields[3]))
			elseif fields[1] == 'R' then
				bridge:AddReskin(fields[2], fields[3], fields[4] == '1')
			end
		end
	end
	for kind, names in pairs(chosen) do
		bridge:Choose(-1, kind == 'big', names[''] == true)
		for index, body in ipairs(bodies) do
			if names[body.name] and body[kind] then bridge:Choose(index - 1, kind == 'big', true) end
		end
	end
	sendPubicHair(bridge)
end

local function sendGarments(bridge)
	bridge:ClearGarments()
	bridge:SetBarefoot(barefoot)
	local worn = {}
	for _, outfit in pairs(kept) do if outfit[7] then worn[outfit[7]] = true end end
	for index, category in ipairs(allGarments()) do
		for _, piece in ipairs(isGarmentOn(category) and category.pieces or {}) do
			if piece.bulge == nil or piece.bulge == withBulge then
				local path, hides, bigPath, colours = piece[1], piece[2], piece[3], piece[4]
				for _, colour in ipairs(colours) do
					local name, parts = colour, 0
					if type(colour) == 'table' then name, parts = colour[1], colour[2] end
					bridge:AddGarment(index, path, name, parts, hides, false, piece.open or false)
					-- The parts are numbered differently there, so all of them are shown.
					if bigPath then bridge:AddGarment(index, bigPath, name, 0, hides, true, piece.open or false) end
				end
				worn[path] = true
			end
		end
	end
	-- Saved outfits need the versions for other bodies too, even if the pants are not ticked any more.
	for _, category in ipairs(allGarments()) do
		for _, piece in ipairs(category.pieces) do
			if worn[piece[1]] then
				for _, fit in ipairs(piece.fits or {}) do bridge:AddGarmentFit(piece[1], fit[1], fit[2]) end
			end
		end
	end
end

local range = 30

local function readSettings()
	local file = io.open('settings.txt', 'r')
	if not file then return end
	for line in file:lines() do
		local key, value = line:match('^(%w+)=(.*)$')
		if chosen[key] then chosen[key][value] = true end
		-- Up to 1.0.1 there was one choice for all men: 0 unchanged, 1 topless, 2 boxer shorts, 3 naked.
		if key == 'clothing' then
			local index = tonumber(value)
			shares = { index == 1 and 100 or 0, index == 2 and 100 or 0, index == 3 and 100 or 0, 0 }
			shares[UNALTERED] = 100 - shares[1] - shares[2] - shares[3]
		end
		if key == 'shares' then
			local topless, sexy, naked = value:match('^(%d+),(%d+),(%d+)$')
			if topless and topless + sexy + naked <= 100 then
				shares = { tonumber(topless), tonumber(sexy), tonumber(naked), 100 - topless - sexy - naked }
			end
		end
		-- Written before the list, so that the default does not come back.
		if key == 'clothesset' then garmentsOff = {} end
		if key == 'clothesoff' then garmentsOff[value] = true end
		if key == 'clotheson' then garmentsOn[value] = true end
		if key == 'logging' then isLogging = value == '1' end
		if key == 'barefoot' then barefoot = value == '1' end
		if key == 'bulge' then withBulge = value == '1' end
		if key == 'range' then range = tonumber(value) or range end
		if key == 'genitalmode' then genitalMode = tonumber(value) or genitalMode end
		if key == 'jiggle' then jiggle = value == '1' end
		if key == 'genitalsset' then genitalTouched = true end
		if key == 'knownmodel' then knownModels[value] = true end
		if key == 'knownbody' then knownBodies[value] = true end
		if key == 'pubicmode' then
			-- Written together with the shapes, so the default ones do not come back.
			pubicMode, pubicShapes = tonumber(value) or pubicMode, {}
		end
		if key == 'pubicshape' then pubicShapes[value] = true end
		if key == 'pubicskin' then hairySkins[value] = true end
		if key == 'pubicskinoff' then hairySkins[value] = false end
		-- Up to 0.27.1 this was chosen for each body with a skin. One yes is enough for the skin.
		if key == 'pubicbody' then hairySkins[skinOf(value)] = true end
		if key == 'pubicbodyoff' and not hairySkins[skinOf(value)] then hairySkins[skinOf(value)] = false end
		if key == 'erect' or key == 'flaccid' then
			-- One model, one shape. An older settings file could name a model both ways; flaccid
			-- wins then, because that is what the game's own meshes always are.
			if key == 'flaccid' or genitalChoice[value] ~= 'flaccid' then genitalChoice[value] = key end
			genitalTouched = true
		end
	end
	file:close()
end

-- A fresh install has no choices saved. The models that were checked are ticked by default, and so are those a later scan adds,
-- unless the user wants none at all. Returns true if the settings have to be saved.
local function defaultGenitals()
	-- Up to the first builds of 0.24.0 the models were numbered anew by every scan. After a new scan such a choice
	-- says nothing any more. If no other is left, the defaults apply again.
	local present, dropped = {}, false
	for _, found in ipairs(genitals) do present[found.key] = true end
	for path in pairs(genitalChoice) do
		if not present[path] and path:match('^mnb\\genitals\\g%d+%.mesh$') then genitalChoice[path], dropped = nil, true end
	end
	if dropped and not next(genitalChoice) then genitalTouched = false end
	-- Settings from before 0.27.0 do not say which models were there, so nothing counts as new.
	local addsNew = next(knownModels) ~= nil and next(genitalChoice) ~= nil
	local hasNew = false
	for _, found in ipairs(genitals) do
		local isNew = not knownModels[found.key]
		if not genitalTouched or (isNew and addsNew and not genitalChoice[found.key]) then
			local kind = recommended(found)
			genitalChoice[found.key] = kind ~= 'off' and kind or nil
		end
		if isNew then knownModels[found.key], hasNew = true, true end
	end
	if next(genitalChoice) then genitalTouched = true end
	return hasNew
end

-- How many of the entries that were found are ticked. The game's own does not count.
local function countChosen(kind)
	local count = 0
	for _, body in ipairs(bodies) do
		if body[kind] and chosen[kind][body.name] then count = count + 1 end
	end
	return count
end

-- At first everything the scan found is ticked. What a later scan adds is ticked too, as long as the user has not unticked anything:
-- somebody who has picked a few wants no others. Returns true if the settings have to be saved.
local function defaultBodies()
	local hasNew = false
	for kind, names in pairs(chosen) do
		-- Older settings do not say what was there, but a choice in them stays.
		local count = countChosen(kind)
		local takesNew = next(knownBodies) ~= nil or count == 0
		for _, body in ipairs(bodies) do
			if body[kind] and knownBodies[body.name] and not names[body.name] then takesNew = false end
		end
		for _, body in ipairs(bodies) do
			if takesNew and body[kind] and not knownBodies[body.name] then
				names[body.name] = true
				-- The game's own was only ticked because there was nothing else.
				if count == 0 then names[''] = nil end
			end
		end
	end
	for _, body in ipairs(bodies) do
		if not knownBodies[body.name] then knownBodies[body.name], hasNew = true, true end
	end
	return hasNew
end

local function writeSettings()
	local file = io.open('settings.txt', 'w')
	if not file then return end
	file:write('shares=', table.concat(shares, ',', 1, 3), '\nrange=', range, '\ngenitalmode=', genitalMode, '\njiggle=', jiggle and '1' or '0', '\nbarefoot=', barefoot and '1' or '0', '\n')
	file:write('logging=', isLogging and '1' or '0', '\n')
	file:write('bulge=', withBulge and '1' or '0', '\nclothesset=1\n')
	for id in pairs(garmentsOff) do file:write('clothesoff=', id, '\n') end
	for id in pairs(garmentsOn) do file:write('clotheson=', id, '\n') end
	for kind, names in pairs(chosen) do
		for name in pairs(names) do file:write(kind, '=', name, '\n') end
	end
	file:write('pubicmode=', pubicMode, '\n')
	for shape in pairs(pubicShapes) do file:write('pubicshape=', shape, '\n') end
	for name, on in pairs(hairySkins) do file:write(on and 'pubicskin=' or 'pubicskinoff=', name, '\n') end
	-- The marker tells "the user chose nothing" apart from "the mod was never set up". Without it the
	-- defaults would come back every time the game starts, even after the player unticked everything.
	if genitalTouched then
		file:write('genitalsset=1\n')
		for path, kind in pairs(genitalChoice) do file:write(kind, '=', path, '\n') end
	end
	for path in pairs(knownModels) do file:write('knownmodel=', path, '\n') end
	for name in pairs(knownBodies) do file:write('knownbody=', name, '\n') end
	file:close()
end

-- Looks to leave alone, one name per line. Kept between game starts.
local excluded, sent = {}, nil

local function readExcluded()
	local file = io.open('excluded.txt', 'r')
	if not file then return end
	for look in file:lines() do
		if look ~= '' then excluded[look] = true end
	end
	file:close()
end

-- Below 20 the game's own distance applies.
local NEAR, FAR = 19, 75
local loggedRange = nil

local function writeExcluded()
	local file = io.open('excluded.txt', 'w')
	if not file then
		showMessage('Cannot write excluded.txt')
		return
	end
	for look in pairs(excluded) do file:write(look, '\n') end
	file:close()
end

-- One line per look, the fields separated by tabs.
local function readOutfits()
	local file = io.open('outfits.txt', 'r')
	if not file then return end
	for line in file:lines() do
		local fields = {}
		for field in (line:gsub('\r$', '') .. '\t'):gmatch('([^\t]*)\t') do fields[#fields + 1] = field end
		local look = table.remove(fields, 1)
		if look ~= '' and (#fields == 6 or #fields == 12) then kept[look] = fields end
	end
	file:close()
end

local function writeOutfits()
	local file = io.open('outfits.txt', 'w')
	if not file then
		showMessage('Cannot write outfits.txt')
		return
	end
	for look, outfit in pairs(kept) do file:write(look, '\t', table.concat(outfit, '\t'), '\n') end
	file:close()
end

local function sendAll(bridge)
	sendBodies(bridge)
	sendGarments(bridge)
	bridge:SetShares(shares[1], shares[2], shares[3])
	bridge:SetRange(range)
	for look in pairs(excluded) do bridge:SetExcluded(CName.new(look), true) end
	sent = true
end

-- The person in the crosshair, and true if it is only the nearest one to it.
local function target()
	local player = Game.GetPlayer()
	if not player then return nil end
	local targeting = Game.GetTargetingSystem()
	for _, way in ipairs({ { true, false }, { false, false }, { false, true } }) do
		local man = targeting:GetLookAtObject(player, way[1], way[2])
		if man and man:IsA('NPCPuppet') then return man, false end
	end
	-- Hands and small gaps make it easy to miss.
	local ok, nearest = pcall(function() return (targeting:GetObjectClosestToCrosshair(player, Game['TSQ_NPC;']())) end)
	if ok and nearest and nearest:IsA('NPCPuppet') then return nearest, true end
	return nil
end

-- index: the place in the list, from 0. The size tells models with the same name apart.
local function describeGenital(index)
	local found = index and genitals[index + 1]
	if not found then return 'none added' end
	local text = found.name
	if found.size ~= '' then text = text .. ', ' .. found.size .. ' cm' end
	return text .. ', ' .. (genitalChoice[found.key] or 'no longer used')
end

-- The trousers a man wears, as lines for the window. For those from the list the name of V's item, for others the file.
local function describeGarment(path, colour)
	for _, category in ipairs(allGarments()) do
		for _, piece in ipairs(category.pieces) do
			local isFitted = false
			for _, fit in ipairs(piece.fits or {}) do isFitted = isFitted or fit[2] == path end
			if piece.isFromMod and (piece[1] == path or isFitted) then
				return { 'Pants', piece[5] .. ', ' .. colour .. (piece.bulge and ', with bulge' or '') .. (piece.open and ', open fly' or '') .. (isFitted and ', version for his body' or '') },
					{ 'Category', category.label }
			end
			if piece[1] == path or piece[3] == path then
				local item = piece[5]
				for index, known in ipairs(piece[4]) do
					if (type(known) == 'table' and known[1] or known) == colour then item = item .. '_' .. piece[6][index] end
				end
				return { 'Pants', item .. ', ' .. colour }, { 'Category', category.label }
			end
		end
	end
	return { 'Pants', 'his own: ' .. (path:match('[^\\]+$') or path) .. ', ' .. colour }
end

-- What the note and the information window show: a list of {label, text}.
local function describe(bridge, man)
	local info = man and bridge:Info(man) or {}
	if #info == 0 then return nil end
	local look, record, name, kind, tone, original, reason, genital, pubic, trousers, colour = unpack(info)
	local body, skin = "the game's own", "the game's own"
	if kind == 'skin' then skin = name end
	if kind == 'body' then
		body, skin = name:match('^(.-) %+ (.*)$')
		if not body then body, skin = name, 'comes with the body' end
	end
	local lines = { { 'Body', body }, { 'Skin', skin }, { 'Skin tone', tone ~= '' and tone or 'unknown' }, { 'Penis', describeGenital(tonumber(genital)) }, { 'Look', look }, { 'Record', record } }
	if kept[look] then lines[#lines + 1] = { 'Outfit', 'saved' } end
	if pubic and pubic ~= '' then lines[#lines + 1] = { 'Pubic hair', (pubic:gsub('_', ' '):gsub('lighting', 'lightning')) } end
	if trousers and trousers ~= '' then
		local pants, category = describeGarment(trousers, colour)
		table.insert(lines, 4, pants)
		if category then table.insert(lines, 5, category) end
	end
	if original ~= '' then lines[#lines + 1] = { 'Original mesh', original:match('[^\\]+$') } end
	if reason ~= '' then lines[#lines + 1] = { 'Left alone', reason } end
	return lines
end

-- The information window: shown without the overlay, the game stands still until it is closed. It follows the crosshair.
-- lines (what it shows), key (who that is), since (when he came into the crosshair), note (for the history, nil once written).
local shown = nil
local REFRESH_SECONDS, NOTE_SECONDS = 0.1, 1
local refreshed = 0

local function writeNote()
	if not shown or not shown.note then return end
	logChoice(shown.note)
	shown.note = nil
end

-- The clock of the PC, because the game's time stands still.
local function refreshInfo(bridge)
	local now = os.clock()
	refreshed = now
	local man, isNearest = target()
	local lines = describe(bridge, man)
	if not lines then
		shown = { lines = { { 'Nobody in the crosshair', 'aim at a man' } } }
		return
	end
	local key = tostring(man:GetEntityID().hash)
	if shown and shown.key == key then
		shown.lines, shown.isNearest = lines, isNearest
		-- Only men who were looked at for a moment, not everyone the view passes.
		if now - shown.since >= NOTE_SECONDS then writeNote() end
		return
	end
	local text = {}
	for _, line in ipairs(lines) do text[#text + 1] = line[1] .. ': ' .. line[2] end
	shown = { lines = lines, isNearest = isNearest, key = key, since = now,
		note = 'noted ' .. table.concat(text, ' | ') .. ' | Parts: ' .. bridge:Describe(man) }
end

-- Counts the frames since the pause was lifted, nil when there is nothing to check.
local lifted = nil

local function setPause(on)
	local ok, problem = pcall(function()
		-- 'None' is the game's empty name. CName.new('') is a curve that does not exist, and the pause then never ends.
		local time, reason, none = Game.GetTimeSystem(), CName.new('MaleNpcBodyInfo'), CName.new('None')
		if on then time:SetTimeDilation(reason, 0.0001, -1.0, none, none) else time:UnsetTimeDilation(reason, none) end
	end)
	lifted = not on and 0 or nil
	if not ok then print('Spicy Male NPC Remix: cannot pause: ' .. tostring(problem)) end
	-- V is not frozen, so the view can still be turned.
	ok, problem = pcall(function() Game.GetTimeSystem():SetIgnoreTimeDilationOnLocalPlayerZero(on) end)
	if not ok then print('Spicy Male NPC Remix: cannot free the view: ' .. tostring(problem)) end
end

-- A frozen game is worse than a leftover entry at normal speed, so make sure the pause is really gone.
local function checkLifted()
	if not lifted then return end
	lifted = lifted + 1
	if lifted < 10 then return end
	lifted = nil
	local ok, problem = pcall(function()
		local time, reason, none = Game.GetTimeSystem(), CName.new('MaleNpcBodyInfo'), CName.new('None')
		if not time:IsTimeDilationActive(reason) then return end
		time:SetTimeDilation(reason, 1.0, -1.0, none, none)
		logChoice('the pause was still active and was set to normal speed')
	end)
	if not ok then print('Spicy Male NPC Remix: cannot check the pause: ' .. tostring(problem)) end
end

local function hideInfo()
	if not shown then return end
	writeNote()
	shown = nil
	setPause(false)
end

local function toggleInfo()
	if shown then return hideInfo() end
	local bridge = getBridge()
	if not bridge then return end
	refreshInfo(bridge)
	setPause(true)
end

-- For all windows. Widths are multiples of the font size, because everyone has another one.
local ACCENT, WARNING = { 0.30, 0.80, 0.82 }, { 1.0, 0.78, 0.35 }

local function colored(color, text) ImGui.TextColored(color[1], color[2], color[3], 1, text) end

local function heading(text)
	ImGui.Spacing()
	colored(ACCENT, text)
	ImGui.Separator()
end

local function wrapped(r, g, b, text)
	ImGui.PushStyleColor(ImGuiCol.Text, r, g, b, 1)
	ImGui.TextWrapped(text)
	ImGui.PopStyleColor(1)
end

local function note(text) wrapped(0.62, 0.62, 0.62, text) end
local function warn(text) wrapped(WARNING[1], WARNING[2], WARNING[3], text) end

-- Belongs to the item drawn before it.
local function hint(text)
	if ImGui.IsItemHovered() then ImGui.SetTooltip(text) end
end

-- A small square in the middle of the screen, white with a dark edge to be visible on everything.
local function drawCrosshair()
	local width, height = GetDisplayResolution()
	local x, y = width / 2, height / 2
	ImGui.SetNextWindowPos(x - 25, y - 25, ImGuiCond.Always)
	ImGui.SetNextWindowSize(50, 50, ImGuiCond.Always)
	local flags = ImGuiWindowFlags.NoTitleBar + ImGuiWindowFlags.NoResize + ImGuiWindowFlags.NoMove + ImGuiWindowFlags.NoScrollbar
		+ ImGuiWindowFlags.NoBackground + ImGuiWindowFlags.NoInputs
	if ImGui.Begin('##MaleNpcBodyCrosshair', flags) then
		local list = ImGui.GetWindowDrawList()
		ImGui.ImDrawListAddRect(list, x - 11, y - 11, x + 11, y + 11, 0xFF000000, 0, 0, 4)
		ImGui.ImDrawListAddRect(list, x - 11, y - 11, x + 11, y + 11, 0xFFFFFFFF, 0, 0, 2)
	end
	ImGui.End()
end

local function drawInfo()
	drawCrosshair()
	ImGui.SetNextWindowPos(60, 200, ImGuiCond.FirstUseEver)
	if ImGui.Begin('Man in the crosshair', ImGuiWindowFlags.AlwaysAutoResize) then
		ImGui.SetWindowFontScale(1.5)
		local column = 9 * ImGui.GetFontSize()
		for _, line in ipairs(shown.lines) do
			colored(ACCENT, line[1])
			ImGui.SameLine(column)
			if line[1] == 'Left alone' then colored(WARNING, line[2]) else ImGui.Text(line[2]) end
		end
		ImGui.SetWindowFontScale(1)
		ImGui.Separator()
		if shown.isNearest then colored(WARNING, 'Nobody exactly in the crosshair, this is the nearest person.') end
		ImGui.TextDisabled('The game is paused, look around to see others. Press the same key again to continue.')
	end
	ImGui.End()
end

local function drawMessage()
	ImGui.SetNextWindowPos(60, 120, ImGuiCond.FirstUseEver)
	if ImGui.Begin('Spicy Male NPC Remix: message', ImGuiWindowFlags.AlwaysAutoResize) then
		ImGui.SetWindowFontScale(1.5)
		ImGui.Text(message.text)
		ImGui.SetWindowFontScale(1)
	end
	ImGui.End()
end

-- Applying the current settings to men who are already there. The game only builds a man again for another look, so he gets
-- one and then his own again. 'Cycle' is the game's word for the next look.
-- waiting: {id, key, isFirst (the player picked him), isNew (he gets another random choice)}. running, by key: id, look (his own), step ('away' or 'back'), waited (since
-- the step began), quiet (since anything changed), seen, rebuilds, stepRebuilds, ticket (his number for the script), isRetried.
local waiting, running = {}, {}
-- What the message at the end says. isAnnounced: the player asked for it, so it is also shown when all went well.
local function newBatch() return { done = 0, failed = 0, gone = 0, isAnnounced = false } end
local batch, lastTicket = newBatch(), 0
-- MOST_PICKED: so many more may run if the player picked them, so that they need not wait for a place.
local NEARBY_METRES, MOST_AT_ONCE, MOST_PICKED, START_SECONDS = 100, 10, 3, 0.1
-- A rebuild that begins while the parts of the last one are still loading can crash the game.
-- NO_NEWS_SECONDS: a changed look counts from then on, even if the script saw no rebuild.
local QUIET_SECONDS, NO_NEWS_SECONDS, GIVE_UP_SECONDS = 2, 4, 8
local sinceStart = 0

local function isWaiting(key)
	for _, other in ipairs(waiting) do if other.key == key then return true end end
	return false
end

-- Each man once, also if he is being changed and waits for another turn.
local function countLeft()
	local count = #waiting
	for key in pairs(running) do if not isWaiting(key) then count = count + 1 end end
	return count
end

local function wearLook(man, look)
	man:PrefetchAppearanceChange(CName.new(look))
	man:ScheduleAppearanceChange(CName.new(look))
end

-- A man who is being changed right now may wait for another turn, because the settings can have changed since.
-- isFirst: the player picked him, so he comes before everyone else, also if he was waiting already.
local function enqueue(man, isFirst, isNew)
	local id = man:GetEntityID()
	local key = tostring(id.hash)
	for index, other in ipairs(waiting) do
		if other.key == key then
			if not isFirst then return end
			isNew = isNew or other.isNew
			table.remove(waiting, index)
			break
		end
	end
	table.insert(waiting, isFirst and 1 or #waiting + 1, { id = id, key = key, isFirst = isFirst, isNew = isNew })
end

-- The nearest first. looks: only men who wear one of these, or nil for everyone.
local function enqueueNearby(bridge, looks)
	local player = Game.GetPlayer()
	if not player then return end
	local men, here = {}, player:GetWorldPosition()
	for _, man in ipairs(bridge:MenNearby(player, NEARBY_METRES)) do
		local job = running[tostring(man:GetEntityID().hash)]
		-- Someone in between wears a look that is not his.
		local look = job and job.look or man:GetCurrentAppearanceName().value
		-- Who is still on the way to the look in between gets the new settings on the way back.
		if (not looks or looks[look]) and not (job and job.step == 'away') then
			local there = man:GetWorldPosition()
			men[#men + 1] = { man = man, far = (there.x - here.x) ^ 2 + (there.y - here.y) ^ 2 + (there.z - here.z) ^ 2 }
		end
	end
	table.sort(men, function(a, b) return a.far < b.far end)
	for _, found in ipairs(men) do enqueue(found.man) end
end

local function applyToAll()
	hideInfo()
	local bridge = getBridge()
	if not bridge then return end
	-- A new run replaces the last one and begins with the nearest again. Men being changed still get their own look back, and those
	-- the player picked keep their place.
	if countLeft() > 0 then
		logChoice('stopped by a new run, not finished: ' .. countLeft() .. ', applied before: ' .. batch.done)
		local picked = {}
		for _, other in ipairs(waiting) do if other.isFirst then picked[#picked + 1] = other end end
		waiting, batch = picked, newBatch()
	end
	enqueueNearby(bridge)
	isDirty = false
	local left = countLeft()
	-- Also when nobody was found: otherwise the history cannot tell that from a key that was not pressed.
	logChoice('search: ' .. bridge:SearchNote())
	if left == 0 then return showMessage('No men nearby') end
	batch.isAnnounced = true
	logChoice('apply to all nearby: ' .. left)
	showMessage('Applying the settings to ' .. left .. (left == 1 and ' man' or ' men') .. '...')
end

local function applyToOne()
	hideInfo()
	local bridge, man = getBridge(), target()
	if not bridge or not man then return showMessage('Nobody in the crosshair') end
	enqueue(man, true, true)
	batch.isAnnounced = true
	local job = running[tostring(man:GetEntityID().hash)]
	local isKept = kept[job and job.look or man:GetCurrentAppearanceName().value]
	showMessage(isKept and 'His outfit is saved, so he keeps it.' or 'New random choice for the man in the crosshair...')
end

-- Starts the first man whose look nobody else is getting right now. onlyPicked: the places for the others are taken.
local function startNext(bridge, onlyPicked)
	local index = 1
	while index <= #waiting do
		local nextUp = waiting[index]
		-- The picked ones are all at the front.
		if onlyPicked and not nextUp.isFirst then return end
		local man = Game.FindEntityByID(nextUp.id)
		local reason = running[nextUp.key] and 'busy' or man and bridge:WatchRebuild(man, lastTicket + 1) or 'gone'
		-- Started twice, the look in between would be taken for his own.
		if reason == 'busy' then
			index = index + 1
		else
			table.remove(waiting, index)
			if reason == '' then
				local look = man:GetCurrentAppearanceName().value
				lastTicket = lastTicket + 1
				if nextUp.isNew then bridge:Reroll(lastTicket) end
				running[nextUp.key] = { ticket = lastTicket, id = nextUp.id, look = look, step = 'away', waited = 0, quiet = 0, seen = look, rebuilds = 0, stepRebuilds = 0 }
				wearLook(man, 'Cycle')
				return
			elseif reason == 'gone' then
				batch.gone = batch.gone + 1
			else
				batch.reason = reason
				-- The message at the end only tells it if he was the only one.
				if nextUp.isFirst then showMessage('Left alone: ' .. reason) end
			end
		end
	end
end

-- True when he is finished. Only his last turn is counted.
local function advance(bridge, key, job, delta)
	local man, rebuilds = Game.FindEntityByID(job.id), bridge:Rebuilds(job.ticket)
	-- Only then may it end early. Everyone else has to get his own look back.
	if not man then
		if not isWaiting(key) then batch.gone = batch.gone + 1 end
		return true
	end
	job.waited, job.quiet = job.waited + delta, job.quiet + delta
	local look = man:GetCurrentAppearanceName().value
	if look ~= job.seen or rebuilds ~= job.rebuilds then job.seen, job.rebuilds, job.quiet = look, rebuilds, 0 end
	local arrived = (look ~= job.look) == (job.step == 'away') and (rebuilds > job.stepRebuilds or job.waited >= NO_NEWS_SECONDS)
	if job.quiet < QUIET_SECONDS or (not arrived and job.waited < GIVE_UP_SECONDS) then return false end
	if job.step == 'away' then
		job.step, job.waited, job.quiet, job.stepRebuilds = 'back', 0, 0, rebuilds
		-- Also when nothing seemed to happen: the change could still come late.
		wearLook(man, job.look)
		return false
	end
	if look ~= job.look and not job.isRetried then
		job.isRetried, job.waited, job.quiet = true, 0, 0
		wearLook(man, job.look)
		return false
	end
	local isDone = look == job.look and bridge:IsApplied(job.ticket)
	if not isWaiting(key) then
		if isDone then batch.done = batch.done + 1 else batch.failed = batch.failed + 1 end
	end
	logChoice((isDone and 'applied to ' or 'NOT applied to ') .. job.look .. ', he wears ' .. look .. ', ' .. bridge:RebuildNote(job.ticket))
	return true
end

local function endBatch()
	local text = 'Applied to ' .. batch.done .. (batch.done == 1 and ' man' or ' men')
	if batch.failed > 0 then text = text .. '\nNo reaction: ' .. batch.failed .. '. They change when they appear anew.' end
	if batch.gone > 0 then text = text .. '\nGone meanwhile: ' .. batch.gone end
	if batch.done + batch.failed + batch.gone == 0 and batch.reason then text = 'Left alone: ' .. batch.reason end
	logChoice((text:gsub('\n', ' ')))
	if batch.isAnnounced or batch.failed > 0 then showMessage(text) end
	batch = newBatch()
end

local function updateRebuilds(delta)
	if countLeft() == 0 then return end
	local bridge = getBridge()
	if not Game.GetPlayer() or not bridge then
		logChoice('stopped by loading, not finished: ' .. countLeft() .. ', applied before: ' .. batch.done)
		waiting, running, batch = {}, {}, newBatch()
		return
	end
	-- Nothing is built in the game's menus, so the time there does not count.
	if Game.GetSystemRequestsHandler():IsGamePaused() then return end
	local count = 0
	for key, job in pairs(running) do
		if advance(bridge, key, job, delta) then
			bridge:StopWatching(job.ticket)
			running[key] = nil
		else
			count = count + 1
		end
	end
	sinceStart = sinceStart + delta
	if sinceStart >= START_SECONDS and count < MOST_AT_ONCE + MOST_PICKED then
		sinceStart = 0
		startNext(bridge, count >= MOST_AT_ONCE)
	end
	if countLeft() == 0 then endBatch() end
end

local function setBlocked(bridge, look, on)
	excluded[look] = on or nil
	bridge:SetExcluded(CName.new(look), on)
	logChoice((on and 'Blocked: ' or 'Unblocked: ') .. look)
end

local function toggleExcluded()
	hideInfo()
	local bridge, man = getBridge(), target()
	if not bridge or not man then
		showMessage('Nobody in the crosshair')
		return
	end
	-- While he is being changed he wears a look that is not his.
	local job = running[tostring(man:GetEntityID().hash)]
	local look = job and job.look or man:GetCurrentAppearanceName().value
	local on = not excluded[look]
	setBlocked(bridge, look, on)
	showMessage((on and 'Blocked: ' or 'Unblocked: ') .. look)
	writeExcluded()
	-- The block is about the look, so the others who wear it change as well.
	enqueue(man, true)
	enqueueNearby(bridge, { [look] = true })
end

-- outfit: nil to release it. SetShares comes last, because it loads the files.
local function setOutfit(bridge, look, outfit)
	kept[look] = outfit
	writeOutfits()
	sendPubicHair(bridge)
	sendGarments(bridge)
	bridge:SetShares(shares[1], shares[2], shares[3])
	logChoice((outfit and 'outfit saved: ' or 'outfit released: ') .. look .. (outfit and ' | ' .. table.concat(outfit, ' | ') or ''))
end

local function toggleOutfit()
	hideInfo()
	local bridge, man = getBridge(), target()
	if not bridge or not man then return showMessage('Nobody in the crosshair') end
	local job = running[tostring(man:GetEntityID().hash)]
	local look = job and job.look or man:GetCurrentAppearanceName().value
	if kept[look] then
		setOutfit(bridge, look, nil)
		return showMessage('Outfit released: ' .. look .. '\nHe gets a random one when he appears again.')
	end
	if excluded[look] then return showMessage('This look is blocked, so there is no outfit to save: ' .. look) end
	local outfit = {}
	for index, field in ipairs(bridge:OutfitOf(man, CName.new(look))) do outfit[index] = field end
	if #outfit == 0 then return showMessage('The mod did not change this person, so there is no outfit to save.') end
	setOutfit(bridge, look, outfit)
	showMessage('Outfit saved: ' .. look)
end

-- The scanner is a DLL for RED4ext. The two talk through files in this folder: "scanner request.txt" from here, "scanner status.txt"
-- from there. One table, because Lua allows only 200 local names in a file.
local Scanner = { status = {}, found = {}, folders = {}, off = {}, typed = '', quiet = 0, wait = 0, age = 0, isSeen = false }

function Scanner.send(lines)
	-- os.rename does not replace files, and the DLL deletes a request when it has read it.
	local pending = io.open('scanner request.txt', 'r')
	if pending then pending:close() return false end
	local file = io.open('scanner request.new', 'w')
	if not file then return false end
	file:write(table.concat(lines, '\n') .. '\n')
	file:close()
	return os.rename('scanner request.new', 'scanner request.txt') and true or false
end

-- Nothing was ever found. The game's own penis models count, so this is only so before the first scan.
function Scanner.isNeeded() return #bodies + #genitals + #removed.bodies + #removed.models == 0 end

function Scanner.isAlive() return Scanner.isSeen and Scanner.quiet < 5 end

-- Between the request and the first status that belongs to it, it counts as scanning, too.
function Scanner.isBusy() return Scanner.status.phase == 'scanning' or Scanner.id ~= nil and Scanner.status.id ~= Scanner.id end

function Scanner.update(delta)
	-- After a long frame, such as loading a save, the DLL gets time to answer.
	Scanner.quiet, Scanner.wait = Scanner.quiet + math.min(delta, 0.5), Scanner.wait - delta
	Scanner.age = Scanner.age + math.min(delta, 0.5)
	if Scanner.wait > 0 then return end
	Scanner.wait = 0.5
	local file = io.open('scanner status.txt', 'r')
	if not file then return end
	local status, found = {}, {}
	for line in file:lines() do
		local key, value = line:match('^(%w+)=([^\r]*)')
		if key == 'found' then
			local manager, path = value:match('^(.-)\t(.+)$')
			if path then found[#found + 1] = { path = path, manager = manager } end
		elseif key then
			status[key] = value
		end
	end
	file:close()
	if not status.beat then return end
	-- The first one may be left from an earlier session. Only a change shows that the DLL is there.
	if Scanner.status.beat and status.beat ~= Scanner.status.beat then Scanner.isSeen, Scanner.quiet = true, 0 end
	Scanner.status, Scanner.found = status, found
end

-- Folders the user added, and those of a mod manager he does not want.
function Scanner.read()
	local file = io.open('scan folders.txt', 'r')
	if not file then return end
	for line in file:lines() do
		local key, path = line:match('^(%l+)=([^\r]+)')
		if key == 'add' then Scanner.folders[#Scanner.folders + 1] = path elseif key == 'off' then Scanner.off[path] = true end
	end
	file:close()
end

function Scanner.save()
	local file = io.open('scan folders.txt', 'w')
	if not file then return end
	for _, path in ipairs(Scanner.folders) do file:write('add=' .. path .. '\n') end
	for path in pairs(Scanner.off) do file:write('off=' .. path .. '\n') end
	file:close()
end

-- Each folder once: { path, manager or nil }.
function Scanner.offered()
	local all, known = {}, {}
	for _, folder in ipairs(Scanner.found) do all[#all + 1] = folder known[folder.path:lower()] = true end
	for _, path in ipairs(Scanner.folders) do if not known[path:lower()] then all[#all + 1] = { path = path } end end
	return all
end

function Scanner.ask(task, details)
	Scanner.count = (Scanner.count or 0) + 1
	local id = os.time() .. '-' .. Scanner.count
	local lines = { task, 'id=' .. id }
	for _, line in ipairs(details) do lines[#lines + 1] = line end
	if Scanner.send(lines) then Scanner.id = id end
end

function Scanner.start()
	local lines = {}
	for _, folder in ipairs(Scanner.offered()) do if not Scanner.off[folder.path] then lines[#lines + 1] = 'folder=' .. folder.path end end
	Scanner.ask('scan', lines)
end

-- What stays when the archive is made smaller: everything that is ticked, for any men, and what saved outfits need. Returns the lines
-- for the request, and how many bodies, models and types of pants would go.
function Scanner.ticked()
	local lines, gone, saved = {}, { 0, 0, 0 }, {}
	for _, outfit in pairs(kept) do
		saved['body ' .. (outfit[2] or '')], saved['model ' .. (outfit[3] or '')], saved['pants ' .. (outfit[7] or '')] = true, true, true
	end
	for _, body in ipairs(bodies) do
		if body.average and chosen.average[body.name] or body.big and chosen.big[body.name] or saved['body ' .. body.name] then
			lines[#lines + 1] = 'body=' .. body.name
		else gone[1] = gone[1] + 1 end
	end
	-- Small, and nobody could tell why they are listed as removed.
	for _, path in ipairs(removed.hidden) do lines[#lines + 1] = 'model=' .. path end
	-- The variants of one file stay or go together.
	local stays = {}
	for _, found in ipairs(genitals) do
		if not stays[found.path] and (genitalChoice[found.key] or saved['model ' .. (found.path:match('[^\\]+$') or '')]) then
			stays[found.path] = true
			lines[#lines + 1] = 'model=' .. found.path
		end
	end
	for _, found in ipairs(genitals) do if not stays[found.path] then gone[2] = gone[2] + 1 end end
	for _, category in ipairs(modGarments) do
		local isUsed = isGarmentOn(category)
		for _, piece in ipairs(category.pieces) do isUsed = isUsed or saved['pants ' .. piece[1]] end
		if isUsed then lines[#lines + 1] = 'pants=' .. category.id else gone[3] = gone[3] + 1 end
	end
	return lines, gone
end

registerForEvent('onInit', function()
	Scanner.read()
	readVersion()
	readBodies()
	sortModels()
	readSettings()
	trimHistory()
	-- Before the game's own bodies are switched on below: that is not the user's choice and must not be saved here.
	local hasNewModels, hasNewBodies = defaultGenitals(), defaultBodies()
	if hasNewModels or hasNewBodies then writeSettings() end
	for kind, names in pairs(chosen) do
		if countChosen(kind) == 0 then names[''] = true end
	end
	readExcluded()
	readOutfits()
end)
registerHotkey('exclude_look', 'Block or unblock the look of the man in the crosshair', toggleExcluded)

registerHotkey('keep_outfit', 'Save or release the outfit of the man in the crosshair', toggleOutfit)
registerHotkey('show_info', 'Pause and show the body of the man in the crosshair (again to continue)', toggleInfo)
registerHotkey('apply_all', 'Apply the current settings to all men nearby', applyToAll)
-- The name is from the test version, so the key stays assigned.
registerHotkey('rebuild_test', 'New random choice for the man in the crosshair', applyToOne)
registerForEvent('onShutdown', hideInfo)

registerForEvent('onUpdate', function(delta)
	-- Another save was loaded or the game was left.
	if shown and not Game.GetPlayer() then hideInfo() end
	if shown and os.clock() - refreshed >= REFRESH_SECONDS then
		local bridge = getBridge()
		if bridge then refreshInfo(bridge) end
	end
	-- After loading, everyone is built with the current settings.
	if isDirty and not isInGame() then isDirty = false end
	Scanner.update(delta)
	checkLifted()
	updateRebuilds(delta)
	if message then
		message.left = message.left - delta
		if message.left <= 0 then message = nil end
	end
	sinceReport = sinceReport + delta
	if not sent then
		local bridge = getBridge()
		if bridge then sendAll(bridge) end
	end
	if sinceReport >= REPORT_SECONDS then
		sinceReport = 0
		saveReport()
	end
end)

registerForEvent('onOverlayOpen', function()
	overlayOpen = true
	loggedRange = range
end)
registerForEvent('onOverlayClose', function()
	overlayOpen = false
	if dragged then saveShares() end
	-- Once, and not for every step while the slider moves.
	if loggedRange and range ~= loggedRange then
		logChoice('distance: ' .. range)
		writeSettings()
	end
	loggedRange = range
end)

-- Naked men, and those in pants with an open fly.
local function anyoneShowsPenis()
	if shares[NAKED] > 0 then return true end
	if shares[SEXY] == 0 then return false end
	for _, category in ipairs(modGarments) do if category.nsfw and isGarmentOn(category) then return true end end
	return false
end

-- isVisible: false if the change does not show on anyone at the moment, so that nobody nearby looks outdated.
local function changed(text, isVisible)
	writeSettings()
	logChoice(text)
	if isVisible ~= false then isDirty = true end
end

-- Returns the new index if another one was chosen. The first index is 0.
local function radios(labels, id, current)
	local new = nil
	for index = 0, #labels - 1 do
		if index > 0 then ImGui.SameLine() end
		if ImGui.RadioButton(labels[index + 1] .. '##' .. id, current == index) and current ~= index then new = index end
	end
	return new
end

local function choose(bridge, kind, name, index, on)
	chosen[kind][name] = on or nil
	bridge:Choose(index, kind == 'big', on)
	logChoice(kind .. ' men: ' .. (name == '' and "The game's own" or name) .. (on and ' on' or ' off'))
end

-- entries: { name, index }. The game's own is active exactly when nothing else is, unless the user adds it to the mix.
local function chooseEntries(bridge, kind, entries, on)
	local before, hasChanged = countChosen(kind), false
	for _, entry in ipairs(entries) do
		if (chosen[kind][entry.name] == true) ~= on then
			choose(bridge, kind, entry.name, entry.index, on)
			hasChanged = true
		end
	end
	if not hasChanged then return end
	local after = countChosen(kind)
	if after == 0 and not chosen[kind][''] then choose(bridge, kind, '', -1, true) end
	if before == 0 and after > 0 then choose(bridge, kind, '', -1, false) end
	-- Once at the end, because the script then loads files.
	sendPubicHair(bridge)
	writeSettings()
	isDirty = true
end

-- One line per entry. Several mean a random mix. Without any, the game's own is active by itself.
local function drawEntry(bridge, kind, label, name, index, right)
	local before = countChosen(kind)
	local on, pressed = ImGui.Checkbox(label .. '##' .. kind .. index, chosen[kind][name] == true)
	local count = bridge:Count(index, kind == 'big')
	-- Men are only counted while there is something to choose from.
	if (on and (name ~= '' or before > 0)) or count > 0 then
		ImGui.SameLine(right)
		ImGui.TextDisabled(count .. (count == 1 and ' man' or ' men'))
		hint('Men who got it since the last load')
	end
	-- The game's own cannot be switched off while it is the only one.
	if not pressed or (name == '' and before == 0) then return end
	chooseEntries(bridge, kind, { { name = name, index = index } }, on)
end

function Scanner.drawProgress()
	local status = Scanner.status
	local current, total = tonumber(status.current) or 0, tonumber(status.total) or 0
	local isStarted = status.id == Scanner.id or not Scanner.id
	local stage = isStarted and status.stage ~= '' and status.stage or 'Starting'
	ImGui.ProgressBar(isStarted and total > 0 and math.min(current / total, 1) or 0, 26 * ImGui.GetFontSize(), 0, stage)
	ImGui.SameLine()
	if ImGui.Button('Cancel##scan') then Scanner.send({ 'cancel' }) end
	if isStarted and status.last and status.last ~= '' then note(status.last) end
	note('You can keep playing. Nothing changes until you restart the game.')
end

function Scanner.drawResult()
	local status = Scanner.status
	local isShrink = status.task == 'shrink'
	if status.phase == 'failed' then
		warn((isShrink and 'The archive could not be made smaller: ' or 'The scan failed: ') .. (status.message or ''))
	elseif status.phase == 'cancelled' then
		note('Cancelled. Everything is as it was before.')
	elseif status.phase == 'done' and (status.message or ''):match('^nothing') then
		warn('Nothing was found in these folders. Everything is as it was before.')
	end
	if status.next == '1' then
		colored(ACCENT, (isShrink and 'The smaller archive' or 'The new scan') .. ' is ready. Restart the game to use it.')
	end
	if (status.installed or ''):match('^failed') then warn('The last result could not be installed when the game started: ' .. status.installed:gsub('^failed: ', '')) end
end

function Scanner.drawFolders()
	note('Folders containing unpacked mods (staging folders).')
	local offered = Scanner.offered()
	for index, folder in ipairs(offered) do
		local on, pressed = ImGui.Checkbox(folder.path .. (folder.manager and '  (' .. folder.manager .. ')' or '') .. '##folder' .. index, not Scanner.off[folder.path])
		if pressed then Scanner.off[folder.path] = not on or nil Scanner.save() end
		if not folder.manager then
			ImGui.SameLine()
			if ImGui.SmallButton('Remove##folder' .. index) then
				for place, path in ipairs(Scanner.folders) do if path == folder.path then table.remove(Scanner.folders, place) break end end
				Scanner.off[folder.path] = nil
				Scanner.save()
			end
		end
	end
	if #offered == 0 then note('No staging folder of Vortex or Mod Organizer 2 was found. Type its path here:') end
	ImGui.SetNextItemWidth(26 * ImGui.GetFontSize())
	Scanner.typed = ImGui.InputText('##newfolder', Scanner.typed, 400)
	ImGui.SameLine()
	local path = Scanner.typed:gsub('^[%s"]+', ''):gsub('[%s"]+$', '')
	if ImGui.Button('Add folder') and path ~= '' then
		Scanner.folders[#Scanner.folders + 1] = path
		Scanner.typed = ''
		Scanner.save()
	end
end

local NOT_SCANNED = 'Nothing found yet. Scan your mods first, in the tab "Settings".'

function Scanner.drawMissing()
	-- It takes a moment until the first sign of life.
	if Scanner.age < 5 then return note('Looking for the scanner ...') end
	warn('The scanner is not running. Check that RED4ext is installed, then restart the game.')
end

local SCAN_HINT = 'Takes about half a minute on a fast PC, and longer on others.\nThe game may run less smoothly during that time.'

function Scanner.drawAgain()
	if ImGui.Button('Scan again##section') then Scanner.start() end
	hint(SCAN_HINT)
end

-- For the first scan: nobody should have to look for it.
function Scanner.drawBigButton()
	local width, height = 16 * ImGui.GetFontSize(), 3 * ImGui.GetFontSize()
	local room = ImGui.GetContentRegionAvail()
	ImGui.Spacing()
	ImGui.SetCursorPosX(ImGui.GetCursorPosX() + math.max(0, (room - width) / 2))
	ImGui.PushStyleColor(ImGuiCol.Button, 0.95, 0.52, 0.08, 1)
	ImGui.PushStyleColor(ImGuiCol.ButtonHovered, 1.0, 0.63, 0.20, 1)
	ImGui.PushStyleColor(ImGuiCol.ButtonActive, 0.80, 0.42, 0.05, 1)
	ImGui.PushStyleColor(ImGuiCol.Text, 0.08, 0.05, 0.02, 1)
	ImGui.SetWindowFontScale(1.6)
	local pressed = ImGui.Button('Scan now##section', width, height)
	ImGui.SetWindowFontScale(1)
	ImGui.PopStyleColor(4)
	hint(SCAN_HINT)
	ImGui.Spacing()
	if pressed then Scanner.start() end
end

-- Above everything else until the first scan is installed: without it, most of the mod does nothing.
function Scanner.drawBanner(place)
	if not Scanner.isNeeded() then return end
	local isAlive = Scanner.isAlive()
	local isReady = isAlive and Scanner.status.next == '1' and not Scanner.isBusy()
	ImGui.Spacing()
	ImGui.SetWindowFontScale(1.6)
	if isReady then warn('Restart the game to finish the scan')
	elseif isAlive and Scanner.isBusy() then warn('Scanning your mods ...')
	elseif isAlive or Scanner.age < 5 then warn('Your mods have not been scanned yet')
	else warn('The scanner is missing') end
	ImGui.SetWindowFontScale(1)
	if not isReady then
		ImGui.TextWrapped('Without a scan this mod only works in a very limited way: men can undress and wear pants of the game, and that is all. '
			.. 'There are no alternative bodies or skins, no pubic hair and no penis models.')
	end
	ImGui.Spacing()
	if not isAlive then
		Scanner.drawMissing()
	elseif isReady then
		note('All bodies and skins it found are switched on at first. You can change that in the other tabs.')
	elseif not Scanner.isBusy() then
		colored(ACCENT, 'Start the scan ' .. place)
	end
	ImGui.Spacing()
	ImGui.Separator()
end

-- Takes out of the archive what is not ticked. Asks first, because only a new scan brings it back.
function Scanner.drawShrink()
	local size = tonumber(Scanner.status.size) or 0
	if size == 0 or Scanner.status.next == '1' then return end
	local lines, gone = Scanner.ticked()
	ImGui.Spacing()
	ImGui.Text('Size of the copies: ' .. size .. ' MB')
	if gone[1] + gone[2] + gone[3] == 0 then
		Scanner.isAsking = false
		return note('To save disk space, untick what you do not want in the other tabs. Then it can be removed from the copies here.')
	end
	if not Scanner.isAsking then
		if ImGui.Button('Remove what is not ticked') then Scanner.isAsking = true end
		hint('Saves disk space. It does not make the game faster.')
		return
	end
	warn(('Remove from the copies: %d bodies and skins, %d penis models, %d types of pants? Your mods are not changed. To get them back, scan again.'):format(gone[1], gone[2], gone[3]))
	if ImGui.Button('Yes, remove them##shrink') then
		Scanner.isAsking = false
		Scanner.ask('shrink', lines)
	end
	ImGui.SameLine()
	if ImGui.Button('No##shrink') then Scanner.isAsking = false end
end

-- Below the lists in the other tabs. kind: only those for these men.
function Scanner.drawRemoved(list, id, kind)
	local names = {}
	for _, entry in ipairs(list) do if not kind or entry[kind] then names[#names + 1] = entry.name end end
	if #names == 0 or not ImGui.CollapsingHeader('Removed to save space  (' .. #names .. ')###removed' .. id) then return end
	note('These are not in the copies any more. To get them back, scan again at the end of the tab "Settings".')
	for _, name in ipairs(names) do ImGui.TextDisabled(name) end
end

-- At the end of the tab "Settings", with room above, because it is no setting for the men.
function Scanner.drawSection()
	for _ = 1, 4 do ImGui.Spacing() end
	ImGui.SetWindowFontScale(1.2)
	heading('Scanning for available and usable mods')
	ImGui.SetWindowFontScale(1)
	local isFirst, isAlive = Scanner.isNeeded(), Scanner.isAlive()
	if isAlive and Scanner.status.old == '1' then
		warn('Please uninstall the separate "Spicy Male NPC Scanner". This mod now contains it.')
	end
	if isFirst then
		-- The banner says the rest.
		if not isAlive then return note('Nothing has been scanned yet, see above.') end
		if Scanner.isBusy() then return Scanner.drawProgress() end
		Scanner.drawResult()
		if Scanner.status.next == '1' then Scanner.drawAgain() else Scanner.drawBigButton() end
		return Scanner.drawFolders()
	end
	local forAverage, forBig, pants = 0, 0, #modGarments
	for _, body in ipairs(bodies) do
		if body.average then forAverage = forAverage + 1 end
		if body.big then forBig = forBig + 1 end
	end
	local scanned = Scanner.status.scanned
	if scanned and scanned ~= '' then ImGui.Text('Last scan: ' .. scanned) end
	ImGui.BulletText('Bodies and skins for average men: ' .. forAverage)
	ImGui.BulletText('Skins for big men: ' .. forBig)
	ImGui.BulletText('Penis models: ' .. #genitals)
	ImGui.BulletText('Types of pants from mods: ' .. pants)
	local without = #removed.bodies + #removed.models + #removed.pants
	if without > 0 then ImGui.BulletText('Removed to save space: ' .. without) end
	if not isAlive then return Scanner.drawMissing() end
	if Scanner.isBusy() then return Scanner.drawProgress() end
	Scanner.drawResult()
	Scanner.drawAgain()
	ImGui.SameLine()
	ImGui.TextDisabled('After installing or updating such mods')
	if ImGui.CollapsingHeader('Folders###folders') then Scanner.drawFolders() end
	Scanner.drawShrink()
end

-- The shares after one of them was set. The others share the rest in the same proportion as before, or equally if they were all at 0.
local function withShare(before, index, value)
	value = math.max(0, math.min(100, value))
	local others = 100 - before[index]
	local after, left, order = {}, 100 - value, {}
	for other = 1, #before do
		if other ~= index then
			local exact = (100 - value) * (others > 0 and before[other] / others or 1 / (#before - 1))
			after[other] = math.floor(exact)
			left = left - after[other]
			order[#order + 1] = { other, exact - after[other] }
		end
	end
	-- What rounding down left over goes to those that lost most.
	table.sort(order, function(a, b) if a[2] ~= b[2] then return a[2] > b[2] end return a[1] < b[1] end)
	for place = 1, left do after[order[place][1]] = after[order[place][1]] + 1 end
	after[index] = value
	return after
end

local function sendShares(bridge, new)
	shares = new
	bridge:SetShares(shares[1], shares[2], shares[3])
end

function saveShares()
	dragged = nil
	changed(('shares: topless %d, sexy pants %d, naked %d, unaltered %d'):format(shares[1], shares[2], shares[3], shares[4]))
end

local function drawShares(bridge)
	-- From dressed to naked.
	for _, index in ipairs({ UNALTERED, 1, SEXY, NAKED }) do
		ImGui.SetNextItemWidth(20 * ImGui.GetFontSize())
		local value, moved = ImGui.SliderInt('##share' .. index, shares[index], 0, 100, '%d%%')
		local isHeld = ImGui.IsItemActive()
		ImGui.SameLine()
		ImGui.Text(SHARES[index])
		if moved then
			-- Always from the start of the movement, so that moving back restores the others. Except from 100: that starts afresh.
			if not dragged or dragged.index ~= index then dragged = { index = index, before = shares } end
			sendShares(bridge, withShare(dragged.before, index, value))
			if value >= 100 then dragged.before = shares end
		end
		-- Once, and not for every step.
		if dragged and dragged.index == index and not isHeld then saveShares() end
	end
end

-- Unaltered men keep the shape of the game's body, so that their clothes fit.
local function drawWhoGetsBodies()
	note('Each undressed man gets one of these at random. Dressed men only get a new skin.')
	if shares[1] + shares[2] + shares[3] > 0 then return end
	for _, body in ipairs(bodies) do
		if body.average and body.group ~= GAME_BODY and chosen.average[body.name] then
			return warn('Nobody is undressed at the moment, so the bodies you ticked are not used. See the tab "Settings".')
		end
	end
end

local function drawBodies(bridge, kind)
	if #bodies + #removed.bodies == 0 then
		heading('No bodies yet')
		return note(NOT_SCANNED)
	end
	if kind == 'big' then
		note('Big men only get a new skin, one of these at random.')
	else
		drawWhoGetsBodies()
	end
	ImGui.Spacing()
	local right = ImGui.GetContentRegionAvail() - 5 * ImGui.GetFontSize()
	drawEntry(bridge, kind, "The game's own", '', -1, right)
	note('What men look like without this mod.')
	local order, groups = {}, {}
	for index, body in ipairs(bodies) do
		if body[kind] then
			if not groups[body.group] then
				groups[body.group] = { selected = 0 }
				-- First the one that fits under all clothes.
				table.insert(order, body.group == GAME_BODY and 1 or #order + 1, body.group)
			end
			local group = groups[body.group]
			group[#group + 1] = { name = body.name, label = body.label, index = index - 1 }
			if chosen[kind][body.name] then group.selected = group.selected + 1 end
		end
	end
	if #order == 0 then
		note(#removed.bodies == 0 and 'The scan found nothing for them.' or 'Nothing else is in the copies for them.')
		return Scanner.drawRemoved(removed.bodies, kind, kind)
	end
	for _, name in ipairs(order) do
		local group = groups[name]
		-- One group alone needs no header.
		local isOpen = #order == 1
		if not isOpen then
			ImGui.SetNextItemOpen(group.selected > 0, ImGuiCond.Once)
			-- What comes after ### is the identity, so that the header stays open when the number changes.
			isOpen = ImGui.CollapsingHeader(name .. (group.selected > 0 and '  (' .. group.selected .. ' selected)' or '') .. '###' .. kind .. name)
			ImGui.Indent()
		end
		if isOpen then
			if #group > 1 then
				if ImGui.SmallButton('All##' .. kind .. name) then chooseEntries(bridge, kind, group, true) end
				ImGui.SameLine()
				if ImGui.SmallButton('None##' .. kind .. name) then chooseEntries(bridge, kind, group, false) end
			end
			for _, entry in ipairs(group) do drawEntry(bridge, kind, entry.label, entry.name, entry.index, right) end
		end
		if #order > 1 then ImGui.Unindent() end
	end
	Scanner.drawRemoved(removed.bodies, kind, kind)
end

-- text: for the history. SetShares comes last, because it loads the files.
local function changeGarments(bridge, text)
	sendGarments(bridge)
	sendShares(bridge, shares)
	-- Naked big men get pants too if no model fits them.
	changed(text, shares[SEXY] + shares[NAKED] > 0)
end

local function drawGarments(bridge)
	if shares[SEXY] == 0 then
		warn('Nobody wears sexy pants at the moment. To change that, raise the slider "Topless, sexy pants" in the tab "Settings".')
	end
	note('Each man gets one of these at random.')
	local on, forBig = 0, false
	for _, choice in ipairs({ 'All', 'None' }) do
		if choice == 'None' then ImGui.SameLine() end
		if ImGui.SmallButton(choice .. '##garments') then
			for _, category in ipairs(allGarments()) do setGarment(category, choice == 'All') end
			changeGarments(bridge, 'sexy clothes: ' .. choice:lower())
		end
	end
	local hasBulge, hasOpen = false, false
	for index, category in ipairs(allGarments()) do
		if index == #GARMENTS + 1 then
			ImGui.Spacing()
			ImGui.Text('From your mods')
		end
		local isOn, pressed = ImGui.Checkbox(category.label .. (category.nsfw and ' (NSFW)' or '') .. '##garments', isGarmentOn(category))
		local fitsBig = false
		for _, piece in ipairs(category.pieces) do
			fitsBig = fitsBig or piece[3] ~= nil
			hasBulge = hasBulge or piece.bulge ~= nil
		end
		if fitsBig then
			ImGui.SameLine()
			ImGui.TextDisabled('also for big men')
		end
		if category.nsfw then
			hasOpen = true
			ImGui.SameLine()
			ImGui.TextDisabled('open fly')
		end
		if pressed then
			setGarment(category, isOn)
			changeGarments(bridge, 'sexy clothes: ' .. category.label .. (isOn and ' on' or ' off'))
		end
		if isGarmentOn(category) then on, forBig = on + 1, forBig or fitsBig end
	end
	if hasBulge then
		local isOn, pressed = ImGui.Checkbox('With bulge##garments', withBulge)
		if pressed then
			withBulge = isOn
			changeGarments(bridge, 'bulge ' .. (isOn and 'on' or 'off'))
		end
	end
	if #modGarments > 0 then note('Pants from mods are very detailed. If the game gets slower in crowds, lower the distance in the tab "Settings".') end
	if hasOpen then note('Pants marked NSFW have an open fly: the men wearing them show their penis. Off at first.') end
	if on == 0 then warn('Nothing is ticked, so men are only topless.')
	elseif not forBig then note('Nothing ticked fits big men, so they are only topless.') end
	ImGui.Spacing()
	local isBare, pressed = ImGui.Checkbox('Barefoot##garments', barefoot)
	hint('Otherwise men keep their shoes')
	if pressed then
		barefoot = isBare
		changeGarments(bridge, 'barefoot ' .. (isBare and 'on' or 'off'))
	end
	Scanner.drawRemoved(removed.pants, 'pants')
end

local function drawSettings(bridge)
	heading('Appearance of male NPCs')
	drawShares(bridge)
	note('Unaltered men keep their original clothes and body, but can get an alternative skin. '
		.. 'Some special NPCs with a unique outfit always keep it.')

	heading('Distance')
	ImGui.Text('Show undressed men up to')
	ImGui.SetNextItemWidth(20 * ImGui.GetFontSize())
	local value, moved = ImGui.SliderInt('##distance', math.max(range, NEAR), NEAR, FAR)
	ImGui.SameLine()
	ImGui.Text(range == 0 and "the game's own distance" or 'metres')
	if moved then
		local before = range
		-- Ctrl+click allows typing any number.
		range = value <= NEAR and 0 or math.min(value, FAR)
		bridge:SetRange(range)
		-- The number counts at once, but whether there is one is decided when a man is built.
		if (before == 0) ~= (range == 0) then isDirty = true end
	end
	note('At this distance you might see NPCs changing their outfit. The game has to be restarted for a change to have an effect.')
	if bridge:RangeInUse() ~= range then warn('Restart the game to use the new distance.') end

	Scanner.drawSection()
end

-- Penis models: which of them are used, and as erect or as flaccid. One model, one shape.
local function countGenitals(kind)
	local count = 0
	for _, found in ipairs(genitals) do
		local choice = genitalChoice[found.key]
		if choice and (not kind or choice == kind) then count = count + 1 end
	end
	return count
end

local function sendModels(bridge, text)
	genitalTouched = true
	sendGenitals(bridge)
	sendPubicHair(bridge)
	changed(text, anyoneShowsPenis())
end

-- Models nobody has checked keep what the user chose.
local function useRecommended(bridge)
	local count = 0
	for _, found in ipairs(genitals) do
		local kind = recommended(found)
		if kind and (genitalChoice[found.key] or 'off') ~= kind then
			genitalChoice[found.key] = kind ~= 'off' and kind or nil
			count = count + 1
		end
	end
	if count > 0 then sendModels(bridge, 'recommended choice for ' .. count .. ' models') end
end

-- A small label with a background. ImGui has none, so it is a button that does nothing and does not react to the mouse.
local function badge(text, id)
	for _, state in ipairs({ 'Button', 'ButtonHovered', 'ButtonActive' }) do ImGui.PushStyleColor(ImGuiCol[state], 0.10, 0.52, 0.55, 1) end
	ImGui.SmallButton(text .. '##' .. id)
	ImGui.PopStyleColor(3)
end

local function drawModels(bridge)
	if ImGui.Button('Recommended##models') then useRecommended(bridge) end
	hint('Sets every model that was checked in the game, and turns off those that did not look right.\nThe others stay as they are.')
	if not ImGui.BeginTable('models', 4, ImGuiTableFlags.RowBg) then return end
	local width = 4 * ImGui.GetFontSize()
	ImGui.TableSetupColumn('Model', ImGuiTableColumnFlags.WidthStretch)
	for _, title in ipairs({ 'Off', 'Flaccid', 'Erect' }) do ImGui.TableSetupColumn(title, ImGuiTableColumnFlags.WidthFixed, width) end
	ImGui.TableHeadersRow()
	local source = nil
	for _, index in ipairs(modelOrder) do
		local found = genitals[index]
		if found.source ~= source and not found.isAlone then
			source = found.source
			ImGui.TableNextRow()
			ImGui.TableNextColumn()
			ImGui.AlignTextToFramePadding()
			colored(ACCENT, source)
		end
		ImGui.TableNextRow()
		ImGui.TableNextColumn()
		if not found.isAlone then ImGui.Indent() end
		ImGui.AlignTextToFramePadding()
		ImGui.Text(found.isAlone and found.name or found.label)
		local tones = found.tone ~= '' and 'Only for men with the skin tone ' .. found.tone or found.fewTones and 'Does not have all skin tones' or nil
		hint(found.name .. '\n' .. found.size .. ' cm, ' .. found.vertices .. ' vertices' .. (tones and '\n' .. tones or '')
			.. (recommended(found) == 'off' and '\nNot recommended, it did not look right in the game' or ''))
		if tones then
			ImGui.SameLine()
			ImGui.TextDisabled(found.tone ~= '' and '(one skin tone)' or '(not all skin tones)')
		end
		if found.dangle ~= '' then
			ImGui.SameLine()
			badge('jiggles', 'jiggles' .. index)
			hint('Moves by itself while "Enable jiggling" is on.')
		end
		if found.big and (found.big[1] ~= '' or found.big[2] ~= '') then
			ImGui.SameLine()
			badge('big men', 'bigmen' .. index)
			hint('The scan also fitted this model to the bodies of big men.')
		end
		if not found.isAlone then ImGui.Unindent() end
		local kind = genitalChoice[found.key]
		for _, choice in ipairs({ 'off', 'flaccid', 'erect' }) do
			ImGui.TableNextColumn()
			-- The game's own never look erect.
			if choice ~= 'erect' or not isTheGameOwn(found) then
				local isOn = (kind or 'off') == choice
				if ImGui.RadioButton('##' .. choice .. index, isOn) and not isOn then
					genitalChoice[found.key] = choice ~= 'off' and choice or nil
					sendModels(bridge, 'genitals: ' .. found.name .. ' ' .. (choice == 'off' and 'not used' or choice))
				end
			end
		end
	end
	ImGui.EndTable()
end

local function drawPenis(bridge)
	heading('Penis')
	if #genitals == 0 then
		note(#removed.models == 0 and NOT_SCANNED or 'No model is left in the copies, so naked men are smooth below the waist.')
		return Scanner.drawRemoved(removed.models, 'models')
	end
	local mode = radios(GENITAL_MODES, 'penis', genitalMode)
	if mode then
		genitalMode = mode
		bridge:SetGenitalMode(mode)
		sendPubicHair(bridge)
		changed('genitals: ' .. GENITAL_MODES[mode + 1], anyoneShowsPenis())
	end
	local on, pressed = ImGui.Checkbox('Enable jiggling##jiggle', jiggle)
	if pressed then
		jiggle = on
		bridge:SetJiggle(jiggle)
		changed('genitals: jiggle ' .. (jiggle and 'on' or 'off'), anyoneShowsPenis())
	end
	local canJiggle = false
	for _, found in ipairs(genitals) do canJiggle = canJiggle or found.dangle ~= '' end
	note(canJiggle and 'Only the models marked "jiggles" in the list below support this. The others do not move by themselves.'
		or 'None of your models support this yet. Scan your mods again, in the tab "Settings".')
	local count = countGenitals()
	-- Otherwise it would look as if the mode did nothing.
	if genitalMode > 0 and count == 0 then
		colored(WARNING, 'No model is chosen, so the most detailed one is used.')
	elseif genitalMode == 2 and countGenitals('erect') == 0 then
		colored(WARNING, 'No model is set to erect, so the flaccid ones are used.')
	elseif genitalMode == 3 and countGenitals('flaccid') == 0 then
		colored(WARNING, 'No model is set to flaccid, so the erect ones are used.')
	end
	if ImGui.CollapsingHeader('Models  (' .. count .. ' of ' .. #genitals .. ' used)###models') then drawModels(bridge) end
	Scanner.drawRemoved(removed.models, 'models')
end

-- The skins average men can have, each once, for the list of those that always have hair.
local function averageSkins()
	local skins, seen = { { key = '', label = "The game's own", isUsed = chosen.average[''] } }, {}
	for _, body in ipairs(bodies) do
		if body.average then
			local skin = seen[body.skin]
			if not skin then
				skin = { key = body.skin, label = body.skin .. ' (own skin)' }
				seen[body.skin] = skin
				skins[#skins + 1] = skin
			end
			if body.label ~= OWN_SKIN then skin.label = body.skin end
			skin.isUsed = skin.isUsed or chosen.average[body.name]
		end
	end
	return skins
end

local function drawPubicHair(bridge)
	heading('Pubic hair')
	if #pubicFits == 0 then return note('Scan your mods first, in the tab "Settings": that fits the hair to your bodies.') end
	local function send(text)
		sendPubicHair(bridge)
		-- Only naked men have it.
		changed('pubic hair: ' .. text, shares[NAKED] > 0)
	end
	local mode = radios(PUBIC_MODES, 'pubic', pubicMode)
	if mode then
		pubicMode = mode
		send(PUBIC_MODES[mode + 1])
	end
	for index, shape in ipairs(PUBIC_SHAPES) do
		if index > 1 then ImGui.SameLine() end
		local on, pressed = ImGui.Checkbox(shape[2] .. '##pubic', pubicShapes[shape[1]] == true)
		if pressed then
			pubicShapes[shape[1]] = on or nil
			send(shape[2] .. (on and ' on' or ' off'))
		end
	end
	if not next(pubicShapes) then colored(WARNING, 'No shape is ticked, so the bush is used.') end
	note('The colour follows his hair.')
	local skins, count = averageSkins(), 0
	for _, skin in ipairs(skins) do if isHairy(skin.key) then count = count + 1 end end
	if not ImGui.CollapsingHeader('Skins that always have it  (' .. count .. ')###hairy') then return end
	ImGui.Indent()
	note('For skins with a hairy chest. It applies whatever is chosen above, also with "None".')
	for index, skin in ipairs(skins) do
		local on, pressed = ImGui.Checkbox(skin.label .. '##hairy' .. index, isHairy(skin.key))
		if skin.isUsed then
			ImGui.SameLine()
			ImGui.TextDisabled('(selected)')
		end
		if pressed then
			hairySkins[skin.key] = on
			send(skin.label .. (on and ': always' or ': like the others'))
		end
	end
	ImGui.Unindent()
end

local function drawNaked(bridge)
	if shares[NAKED] == 0 then
		warn('Nobody is naked at the moment. To change that, raise the slider "Naked" in the tab "Settings".')
	end
	note('Big men only get models marked "big men".')
	drawPenis(bridge)
	drawPubicHair(bridge)
end

-- Whether it is asking before clearing the list of blocked looks.
local clearing = false

local function drawCharacters(bridge)
	local looks = {}
	for look in pairs(excluded) do looks[#looks + 1] = look end
	table.sort(looks)
	heading('Blocked characters')
	note(#looks == 0 and 'Nobody is blocked. Aim at a man and use the hotkey to keep his look as the game made it.'
		or 'These looks keep their own body and clothes.')
	local removed = {}
	for _, look in ipairs(looks) do
		if ImGui.Button('Remove##' .. look) then removed[#removed + 1] = look end
		ImGui.SameLine()
		ImGui.Text(look)
	end
	if #looks == 0 then
		clearing = false
	elseif not clearing then
		if ImGui.Button('Clear the list') then clearing = true end
	else
		colored(WARNING, string.format('Remove all %d entries?', #looks))
		ImGui.SameLine()
		if ImGui.Button('Yes##clear') then removed, clearing = looks, false end
		ImGui.SameLine()
		if ImGui.Button('No##clear') then clearing = false end
	end
	if #removed > 0 then
		local names = {}
		for _, look in ipairs(removed) do
			setBlocked(bridge, look, false)
			names[look] = true
		end
		writeExcluded()
		enqueueNearby(bridge, names)
	end

	heading('Saved outfits')
	local saved = {}
	for look in pairs(kept) do saved[#saved + 1] = look end
	table.sort(saved)
	note('Saved outfits stay the same after loading. Everyone with the same look gets them too.')
	if ImGui.Button('Save the outfit of the man in the crosshair') then
		local man = target()
		local look = man and man:GetCurrentAppearanceName().value
		if look and kept[look] then showMessage('Already saved: ' .. look) else toggleOutfit() end
	end
	local released = nil
	for _, look in ipairs(saved) do
		if ImGui.Button('Release##' .. look) then released = look end
		ImGui.SameLine()
		ImGui.Text(look)
	end
	if released then setOutfit(bridge, released, nil) end

	heading('Hotkeys')
	note('Set the keys in the overlay under "Bindings".')
	ImGui.BulletText('Pause and show body, skin and look of the man in the crosshair')
	ImGui.BulletText('Block or unblock his look')
	ImGui.BulletText('Save or release his outfit')
	ImGui.BulletText('Give him a new random choice')
	ImGui.BulletText('Apply the settings to all men nearby')

	heading('Troubleshooting')
	local isOn, pressed = ImGui.Checkbox('Write report.txt and history.txt##logging', isLogging)
	if pressed then
		isLogging = isOn
		writeSettings()
		logChoice('writing switched on')
		saveReport()
	end
	note('Only needed to track down a problem.')
end

-- Always visible below the tabs.
local function drawFooter()
	ImGui.Separator()
	local left, width = countLeft(), ImGui.GetContentRegionAvail()
	-- In the main menu there is nobody to change.
	if not isInGame() then
		ImGui.AlignTextToFramePadding()
		ImGui.SetCursorPosX(width - ImGui.CalcTextSize(version))
		return ImGui.TextDisabled(version)
	end
	local isHighlighted = isDirty and left == 0
	if isHighlighted then
		ImGui.PushStyleColor(ImGuiCol.Button, 0.10, 0.52, 0.55, 1)
		ImGui.PushStyleColor(ImGuiCol.ButtonHovered, 0.14, 0.64, 0.67, 1)
		ImGui.PushStyleColor(ImGuiCol.ButtonActive, 0.08, 0.42, 0.45, 1)
	end
	local pressed = ImGui.Button('Apply to men nearby')
	if isHighlighted then ImGui.PopStyleColor(3) end
	hint('For men within 100 m. Each of them briefly wears another look.\nAvoid saving the game until it is done.')
	ImGui.SameLine()
	if left > 0 then
		local finished = batch.done + batch.failed + batch.gone
		ImGui.ProgressBar(finished / (finished + left), 14 * ImGui.GetFontSize(), 0, left .. ' left')
	elseif isDirty then
		colored(WARNING, 'Changed. Men nearby still look as before.')
	else
		ImGui.TextDisabled('New men get the settings by themselves.')
	end
	ImGui.SameLine(width - ImGui.CalcTextSize(version))
	ImGui.TextDisabled(version)
	if pressed then applyToAll() end
end

local TABS = {
	{ 'Settings', drawSettings },
	{ 'Average men', function(bridge) drawBodies(bridge, 'average') end },
	{ 'Big men', function(bridge) drawBodies(bridge, 'big') end },
	{ 'Sexy pants', drawGarments },
	{ 'Nudity', drawNaked },
	{ 'Characters', drawCharacters },
}

local function drawWindow(bridge)
	Scanner.drawBanner('at the bottom of the tab "Settings".')
	if not ImGui.BeginTabBar('tabs') then return end
	for _, tab in ipairs(TABS) do
		if ImGui.BeginTabItem(tab[1]) then
			-- One area per tab, so that each keeps its place when scrolled. Below it is room for the footer.
			if ImGui.BeginChild(tab[1], 0, -1.4 * ImGui.GetFrameHeightWithSpacing()) then tab[2](bridge) end
			ImGui.EndChild()
			ImGui.EndTabItem()
		end
	end
	ImGui.EndTabBar()
	drawFooter()
end

local STYLE = {
	{ 'CheckMark', 0.30, 0.80, 0.82, 1 }, { 'SliderGrab', 0.30, 0.80, 0.82, 0.8 },
	{ 'Header', 0.30, 0.80, 0.82, 0.16 }, { 'HeaderHovered', 0.30, 0.80, 0.82, 0.28 }, { 'HeaderActive', 0.30, 0.80, 0.82, 0.36 },
}

registerForEvent('onDraw', function()
	if shown then drawInfo() end
	if message then drawMessage() end
	if not overlayOpen then return end
	local bridge = getBridge()
	local size = ImGui.GetFontSize()
	ImGui.SetNextWindowSize(44 * size, 42 * size, ImGuiCond.FirstUseEver)
	-- Narrower, the line at the bottom would not fit.
	ImGui.SetNextWindowSizeConstraints(40 * size, 20 * size, 200 * size, 200 * size)
	for _, color in ipairs(STYLE) do ImGui.PushStyleColor(ImGuiCol[color[1]], color[2], color[3], color[4], color[5]) end
	-- The part after ## is new, so that the size of the old window is not used.
	if ImGui.Begin('Spicy Male NPC Remix##tabs') then
		if bridge then
			drawWindow(bridge)
		else
			ImGui.TextWrapped('No game loaded, or the redscript part is missing.')
			-- A good moment to scan: the game has nothing else to do.
			Scanner.drawBanner('below.')
			if Scanner.isAlive() then Scanner.drawSection() end
		end
	end
	ImGui.End()
	ImGui.PopStyleColor(#STYLE)
end)
