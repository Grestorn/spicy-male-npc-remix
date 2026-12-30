-- Spicy Male NPC Remix: mode selection and report for BodyTweaks.reds.
local SYSTEM = 'SpicyMaleNpcRemix.BodyTweaksBridge'
local REPORT_SECONDS = 10
-- Same order as m_clothing in BodyTweaks.reds.
local CLOTHING = { 'Unchanged', 'Topless', 'Boxer shorts', 'Naked' }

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

local function saveReport()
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

-- What "Scan Mods" found, in the order the script gets it. name, average and big (whether it fits them), lines (for the script).
-- group and label: where the menu lists it. skin: what the choice of pubic hair is remembered by.
local bodies = {}
local OWN_SKIN, GAME_BODY = 'Own skin', "The game's body with another skin"
-- Genital meshes that "Scan Mods" copied: name, path, vertices, size. A model is used erect OR flaccid, never
-- both; a model with neither ticked is not used at all. The game's own meshes can only ever be flaccid.
local genitals = {}
local GENITAL_MODES = { 'None', 'Mixed', 'Erect', 'Flaccid' }
-- Checked in the game by eye on 2026-12-29. The ID comes from the shape, so it is the same on every PC. After it the
-- variant, if the model has several.
local RECOMMENDED = {
	['62fae00e534b9e78'] = 'flaccid', ['57598401e672aa10'] = 'flaccid', ['afa044e601b1e8f9'] = 'flaccid', ['1fda988e270be0b6'] = 'flaccid',
	['ea0ad601d10a3f19'] = 'flaccid', ['db93065dd929403c'] = 'flaccid',
	-- GYMFIEND VTK
	['291a00bfdf94d51e'] = 'flaccid',
	-- Appearance Menu Mod
	['5aed22d2d6a62a00'] = 'flaccid', ['b1d8224cee240b6a'] = 'erect', ['c8657b9a7426cfa9'] = 'flaccid', ['04d20314a5a26afa'] = 'flaccid',
	['b8276345d32d5911'] = 'erect', ['5c05bafcc004753e'] = 'flaccid', ['645eb31abd7237ba'] = 'flaccid', ['fd819e553f096c04'] = 'flaccid',
	-- Bag of Dicks: regular, large, extra large
	['bf13edcb7d1ecc09|1'] = 'erect', ['bf13edcb7d1ecc09|2'] = 'erect', ['bf13edcb7d1ecc09|4'] = 'erect', ['bf13edcb7d1ecc09|8'] = 'erect',
	['c2317773364de735|1'] = 'erect', ['c2317773364de735|2'] = 'erect', ['c2317773364de735|4'] = 'erect', ['c2317773364de735|8'] = 'erect',
	['ae4a5d8aaca1393d|1'] = 'erect', ['ae4a5d8aaca1393d|2'] = 'erect', ['ae4a5d8aaca1393d|4'] = 'erect', ['ae4a5d8aaca1393d|8'] = 'erect',
	-- Lizzie's Braindances
	['099ffa895d34eade'] = 'flaccid',
	-- MascV Gens
	['d7dcc34d84c52122'] = 'flaccid', ['491ae1d3ce36f519'] = 'flaccid',
	-- Clouds nude patch
	['218b727baaeff9cc'] = 'erect',
}
local genitalMode = 1
local genitalChoice = {}
local genitalTouched = false
-- Models that were in the list before, by key, so that those a later scan adds can get their default.
local knownModels = {}
-- The order in the menu, as indexes of genitals: those of one source together.
local modelOrder = {}
-- Pubic hair that "Scan Mods" fitted: { body path, how its file names begin }. The shapes are skins of the game's mesh.
local pubicFits = {}
local PUBIC_MODES = { 'None', 'Some men', 'All men' }
local PUBIC_SHAPES = { { 'bush', 'Bush' }, { 'landing_strip', 'Landing strip' }, { 'chaplin', 'Chaplin' }, { 'heart', 'Heart' }, { 'lighting_bolt', 'Lightning bolt' } }
local pubicMode = 1
local pubicShapes = { bush = true }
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

-- Nil for models nobody has checked.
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
		if fields[1] == 'G' then
			-- tone: the only one it has. part: which variant in the file, 0 for the whole file. key: what the settings remember.
			local part = tonumber(fields[8]) or 0
			genitals[#genitals + 1] = { name = fields[2], path = fields[3], vertices = tonumber(fields[4]) or 0, size = fields[5] or '', fewTones = fields[6] == '1',
				-- direct: a path of the mod itself, for a model that cannot be copied.
				direct = fields[9] or '', tone = fields[7] or '', part = part, key = part > 0 and fields[3] .. '|' .. part or fields[3] }
			-- The game's own models with a single skin tone look wrong on everyone. Filtered here, so that it needs no new scan.
			if isTheGameOwn(genitals[#genitals]) and genitals[#genitals].fewTones then genitals[#genitals] = nil end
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

-- After the bodies, the choice of them and the models: the script loads the files these need.
local function sendPubicHair(bridge)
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
	for index, found in ipairs(genitals) do
		bridge:AddGenital(found.direct ~= '' and found.direct or found.path, found.vertices, found.part, found.tone, found.path:match('[^\\]+$'))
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

local clothing, range = 0, 40

local function readSettings()
	local file = io.open('settings.txt', 'r')
	if not file then return end
	for line in file:lines() do
		local key, value = line:match('^(%w+)=(.*)$')
		if chosen[key] then chosen[key][value] = true end
		if key == 'clothing' then clothing = tonumber(value) or clothing end
		if key == 'range' then range = tonumber(value) or range end
		if key == 'genitalmode' then genitalMode = tonumber(value) or genitalMode end
		if key == 'genitalsset' then genitalTouched = true end
		if key == 'knownmodel' then knownModels[value] = true end
		if key == 'pubicmode' then
			-- Written together with the shapes, so the default one does not come back.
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
		if not genitalTouched or (isNew and addsNew and not genitalChoice[found.key]) then genitalChoice[found.key] = recommended(found) end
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

local function writeSettings()
	local file = io.open('settings.txt', 'w')
	if not file then return end
	file:write('clothing=', clothing, '\nrange=', range, '\ngenitalmode=', genitalMode, '\n')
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
local NEAR, FAR = 19, 50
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

local function sendAll(bridge)
	sendBodies(bridge)
	bridge:SetClothing(clothing)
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

-- What the note and the information window show: a list of {label, text}.
local function describe(bridge, man)
	local info = man and bridge:Info(man) or {}
	if #info == 0 then return nil end
	local look, record, name, kind, tone, original, reason, genital, pubic = unpack(info)
	local body, skin = "the game's own", "the game's own"
	if kind == 'skin' then skin = name end
	if kind == 'body' then
		body, skin = name:match('^(.-) %+ (.*)$')
		if not body then body, skin = name, 'comes with the body' end
	end
	local lines = { { 'Body', body }, { 'Skin', skin }, { 'Skin tone', tone ~= '' and tone or 'unknown' }, { 'Penis', describeGenital(tonumber(genital)) }, { 'Look', look }, { 'Record', record } }
	if pubic and pubic ~= '' then lines[#lines + 1] = { 'Pubic hair', (pubic:gsub('_', ' '):gsub('lighting', 'lightning')) } end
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
-- waiting: {id, key}. running, by key: id, look (his own), step ('away' or 'back'), waited (since the step began), quiet (since
-- anything changed), seen, rebuilds, stepRebuilds, ticket (his number for the script), isRetried.
local waiting, running = {}, {}
-- What the message at the end says. isAnnounced: the player asked for it, so it is also shown when all went well.
local function newBatch() return { done = 0, failed = 0, gone = 0, isAnnounced = false } end
local batch, lastTicket = newBatch(), 0
local NEARBY_METRES, MOST_AT_ONCE, START_SECONDS = 100, 10, 0.1
-- A rebuild that begins while the parts of the last one are still loading can crash the game.
-- NO_NEWS_SECONDS: a changed look counts from then on, even if the script saw no rebuild.
local QUIET_SECONDS, NO_NEWS_SECONDS, GIVE_UP_SECONDS = 2, 4, 8
local sinceStart = 0

local function countLeft()
	local count = #waiting
	for _ in pairs(running) do count = count + 1 end
	return count
end

local function wearLook(man, look)
	man:PrefetchAppearanceChange(CName.new(look))
	man:ScheduleAppearanceChange(CName.new(look))
end

-- A man who is being changed right now may wait for another turn, because the settings can have changed since.
local function enqueue(man)
	local id = man:GetEntityID()
	local key = tostring(id.hash)
	for _, other in ipairs(waiting) do if other.key == key then return end end
	waiting[#waiting + 1] = { id = id, key = key }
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
		if not looks or looks[look] then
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
	enqueue(man)
	batch.isAnnounced = true
	showMessage('Applying the settings to the man in the crosshair...')
end

-- Starts the first man whose look nobody else is getting right now.
local function startNext(bridge)
	local index = 1
	while index <= #waiting do
		local nextUp = waiting[index]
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
				running[nextUp.key] = { ticket = lastTicket, id = nextUp.id, look = look, step = 'away', waited = 0, quiet = 0, seen = look, rebuilds = 0, stepRebuilds = 0 }
				wearLook(man, 'Cycle')
				return
			elseif reason == 'gone' then
				batch.gone = batch.gone + 1
			else
				batch.reason = reason
			end
		end
	end
end

-- True when he is finished.
local function advance(bridge, job, delta)
	local man, rebuilds = Game.FindEntityByID(job.id), bridge:Rebuilds(job.ticket)
	-- Only then may it end early. Everyone else has to get his own look back.
	if not man then
		batch.gone = batch.gone + 1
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
	if isDone then batch.done = batch.done + 1 else batch.failed = batch.failed + 1 end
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
		if advance(bridge, job, delta) then
			bridge:StopWatching(job.ticket)
			running[key] = nil
		else
			count = count + 1
		end
	end
	sinceStart = sinceStart + delta
	if sinceStart >= START_SECONDS and count < MOST_AT_ONCE then
		sinceStart = 0
		startNext(bridge)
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
	enqueue(man)
	enqueueNearby(bridge, { [look] = true })
end

-- What "Scan Mods" wrote about its last run: date, program (its folder), folders (searched), notes (what it left out and why).
local lastScan = nil

local function readLastScan()
	lastScan = { folders = {}, notes = {} }
	local file = io.open('body_finder/last search.txt', 'r')
	if not file then return end
	for line in file:lines() do
		line = line:gsub('\r$', '')
		local key, value = line:match('^(%u%l+): (.*)$')
		if key == 'Date' then
			lastScan.date = value
		elseif key == 'Program' then
			lastScan.program = value
		elseif key == 'Folder' then
			lastScan.folders[#lastScan.folders + 1] = value
		elseif line:match('^  Skipped') or line:match('^  No mod for the game in') or line:match('could not be unpacked completely') or line:match('^  Folder is gone') or line:match('^  No pubic hair') then
			lastScan.notes[#lastScan.notes + 1] = line:match('^%s*(.*)$')
		elseif line:match('^      %S') and #lastScan.notes > 0 and lastScan.notes[#lastScan.notes]:match('such as$') then
			lastScan.notes[#lastScan.notes] = lastScan.notes[#lastScan.notes] .. ' ' .. line:match('^%s*(.*)$')
		end
	end
	file:close()
end

registerForEvent('onInit', function()
	readVersion()
	readBodies()
	readLastScan()
	sortModels()
	readSettings()
	trimHistory()
	-- Before the game's own bodies are switched on below: that is not the user's choice and must not be saved here.
	if defaultGenitals() then writeSettings() end
	for kind, names in pairs(chosen) do
		if countChosen(kind) == 0 then names[''] = true end
	end
	readExcluded()
end)
registerHotkey('exclude_look', 'Block or unblock the look of the man in the crosshair', toggleExcluded)

registerHotkey('show_info', 'Pause and show the body of the man in the crosshair (again to continue)', toggleInfo)
registerHotkey('apply_all', 'Apply the current settings to all men nearby', applyToAll)
-- The name is from the test version, so the key stays assigned.
registerHotkey('rebuild_test', 'Apply the current settings to the man in the crosshair', applyToOne)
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
	-- Once, and not for every step while the slider moves.
	if loggedRange and range ~= loggedRange then
		logChoice('distance: ' .. range)
		writeSettings()
	end
	loggedRange = range
end)

-- isNaked: it only shows on naked men, so nobody nearby looks outdated while there are none.
local function changed(text, isNaked)
	writeSettings()
	logChoice(text)
	if not isNaked or clothing == 3 then isDirty = true end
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

local function drawSteps()
	ImGui.TextWrapped('1. Close the game.')
	ImGui.TextWrapped('2. In the game folder, open bin\\x64\\plugins\\cyber_engine_tweaks\\mods\\spicy_male_npc_remix.')
	ImGui.TextWrapped('3. Start "Scan Mods.bat". It suggests the staging folder of Vortex or Mod Organizer 2.')
	if lastScan and lastScan.program then
		if ImGui.Button('Copy the path of this folder') then ImGui.SetClipboardText(lastScan.program) end
		hint(lastScan.program)
	end
	note('Why the staging folder? Many body and skin mods replace the same files, so only one of them can be active in the game. '
		.. 'This mod can use all of them at the same time, also those that are not active.')
	note('Mods that are installed in the game are searched as well. Put other downloads into "Put body mods here".')
end

local function setClothing(bridge, choice)
	clothing = choice
	bridge:SetClothing(choice)
	changed('clothes: ' .. CLOTHING[choice + 1])
end

-- Clothes are made for the game's own body. A skin alone does not change the shape.
local function drawClothesWarning(bridge)
	if clothing ~= 0 then return end
	local hasOtherShape = false
	for _, body in ipairs(bodies) do
		if body.average and body.group ~= GAME_BODY and chosen.average[body.name] then hasOtherShape = true end
	end
	if not hasOtherShape then return end
	warn("Clothes are made for the game's own body. The bodies you have chosen can poke through them. \"Topless\" or less is recommended.")
	if ImGui.Button('Switch to "Topless"') then setClothing(bridge, 1) end
	ImGui.Spacing()
end

local function drawBodies(bridge, kind)
	if #bodies == 0 then
		heading('No bodies yet')
		return drawSteps()
	end
	if kind == 'big' then
		note('Big men keep their own shape and can get another skin. Tick several, and each man gets one of them at random.')
	else
		drawClothesWarning(bridge)
		note('Tick several, and each man gets one of them at random.')
	end
	ImGui.Spacing()
	local right = ImGui.GetContentRegionAvail() - 5 * ImGui.GetFontSize()
	drawEntry(bridge, kind, "The game's own", '', -1, right)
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
	if #order == 0 then return note('"Scan Mods" found nothing for them.') end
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
end

local function drawClothes(bridge)
	heading('What men wear')
	local choice = radios(CLOTHING, 'clothes', clothing)
	if choice then setClothing(bridge, choice) end
	drawClothesWarning(bridge)
	note('Big men undress too. Men whose outfit cannot be taken off stay dressed.')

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
	note('Further away they wear their original clothes. With 40 or more you will hardly see them change.')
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
	changed(text, true)
end

-- Models nobody has checked keep what the user chose.
local function useRecommended(bridge)
	local count = 0
	for _, found in ipairs(genitals) do
		local kind = recommended(found)
		if kind and genitalChoice[found.key] ~= kind then
			genitalChoice[found.key] = kind
			count = count + 1
		end
	end
	if count > 0 then sendModels(bridge, 'recommended choice for ' .. count .. ' models') end
end

local function drawModels(bridge)
	if ImGui.Button('Recommended##models') then useRecommended(bridge) end
	hint('Sets every model that was checked in the game.\nThe others stay as they are.')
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
		hint(found.name .. '\n' .. found.size .. ' cm, ' .. found.vertices .. ' vertices' .. (tones and '\n' .. tones or ''))
		if tones then
			ImGui.SameLine()
			ImGui.TextDisabled(found.tone ~= '' and '(one skin tone)' or '(not all skin tones)')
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
	if #genitals == 0 then return note('No models yet. Close the game and run "Scan Mods" once.') end
	local mode = radios(GENITAL_MODES, 'penis', genitalMode)
	if mode then
		genitalMode = mode
		bridge:SetGenitalMode(mode)
		sendPubicHair(bridge)
		changed('genitals: ' .. GENITAL_MODES[mode + 1], true)
	end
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
	if #pubicFits == 0 then return note('Close the game and run "Scan Mods" once: it fits the hair to your bodies.') end
	local function send(text)
		sendPubicHair(bridge)
		changed('pubic hair: ' .. text, true)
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
	if clothing ~= 3 then
		ImGui.AlignTextToFramePadding()
		colored(WARNING, 'Nobody is naked at the moment.')
		ImGui.SameLine()
		if ImGui.Button('Undress men completely') then setClothing(bridge, 3) end
	end
	note('For average men. Big men and sick people keep their own look below the waist.')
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

	heading('Hotkeys')
	note('Set the keys in the overlay under "Bindings".')
	ImGui.BulletText('Pause and show body, skin and look of the man in the crosshair')
	ImGui.BulletText('Block or unblock his look')
	ImGui.BulletText('Apply the settings to him')
	ImGui.BulletText('Apply the settings to all men nearby')
end

local function drawScan()
	heading('Last scan')
	if #bodies + #genitals == 0 then
		note('There was none yet, or it found nothing.')
	else
		if lastScan.date then ImGui.Text(lastScan.date) end
		ImGui.Text('Bodies and skins: ' .. #bodies .. ', penis models: ' .. #genitals)
	end
	if #lastScan.folders > 0 then
		note('Searched folders:')
		for _, folder in ipairs(lastScan.folders) do ImGui.TextWrapped(folder) end
	end
	if #lastScan.notes > 0 and ImGui.CollapsingHeader('Left out  (' .. #lastScan.notes .. ')###leftout') then
		for _, text in ipairs(lastScan.notes) do ImGui.TextWrapped(text) end
	end

	heading('Scan again')
	note('After installing or updating body, skin or penis mods. This cannot be done from here: the game reads new files only when it starts.')
	drawSteps()
end

-- Always visible below the tabs.
local function drawFooter()
	ImGui.Separator()
	local left, width = countLeft(), ImGui.GetContentRegionAvail()
	local isLoaded = isInGame()
	local isHighlighted = isDirty and isLoaded and left == 0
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
	elseif not isLoaded then
		ImGui.TextDisabled('The settings apply when you load a saved game.')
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
	{ 'Average men', function(bridge) drawBodies(bridge, 'average') end },
	{ 'Big men', function(bridge) drawBodies(bridge, 'big') end },
	{ 'Clothes', drawClothes },
	{ 'Naked men', drawNaked },
	{ 'Characters', drawCharacters },
	{ 'Scan', drawScan },
}

local function drawWindow(bridge)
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
		end
	end
	ImGui.End()
	ImGui.PopStyleColor(#STYLE)
end)
