local obs = obslua
local ffi
local shell
local kernel
local winmm
local audio_buffer, playing_buffer, audio_key
local warning_buffer, warning_volume
local warn_hud = true
local warn_sound = false
local warn_seconds = 5
local pending_count = 0
local warning_timer_active = false
local visual_enabled = true
local notification_timing = "saved"
local monitor_choice = "primary"
local settings_section = "general"
local hotkey_id
local loaded = false
local wide
local enabled = true
local duration = 3
local corner = "tr"
local sound = "digital"
local opacity = 95
local background = "171C24"
local accent = "67E6A8"
local foreground = "F4F6F9"
local custom_path = ""
local volume = 50
local popup_size = 100
local animation = "none"
local voices = {
    {"voice_bruh", "Voice: Replay saved, bruh"},
    {"voice_gamer", "Voice: Clip that!"},
    {"voice_chill", "Voice: Got it, bro"},
    {"voice_tactical", "Voice: Replay secured"},
    {"voice_sarcastic", "Voice: Wow, you're actually good"},
    {"voice_hype", "Voice: Let's gooo!"},
    {"voice_robotic", "Voice: Replay successfully saved"},
    {"voice_cinematic", "Voice: That one is going in the montage"}
}
local function voice_exists(id)
    local f = io.open(script_path() .. "voices/" .. id .. ".wav", "rb")
    if not f then return false end
    f:close()
    return true
end
local ready = false

local function setup()
    local ok, err = pcall(function()
        ffi = require("ffi")
        ffi.cdef[[
            int __stdcall MultiByteToWideChar(unsigned int CodePage, unsigned long dwFlags,
                const char *lpMultiByteStr, int cbMultiByte, wchar_t *lpWideCharStr, int cchWideChar);
            intptr_t __stdcall ShellExecuteW(void *hwnd, const wchar_t *operation, const wchar_t *file,
                const wchar_t *parameters, const wchar_t *directory, int show);
            int __stdcall PlaySoundW(const void *sound, void *module, unsigned int flags);
            void *__stdcall GlobalAlloc(unsigned int flags, size_t bytes);
            void *__stdcall GlobalFree(void *memory);
        ]]
        shell = ffi.load("shell32")
        kernel = ffi.load("kernel32")
        winmm = ffi.load("winmm")
    end)
    if not ok then obs.script_log(obs.LOG_ERROR, "Windows notification setup failed: " .. tostring(err)) end
    return ok
end

local function clear_cached_audio()
    if audio_buffer ~= nil and audio_buffer ~= playing_buffer then kernel.GlobalFree(audio_buffer) end
    audio_buffer = nil
    audio_key = nil
end

-- Validate the complete PCM container before handing it to the Windows audio API.
local function pcm_data(raw)
    local function u16(i) local a,b=raw:byte(i,i+1); if not b then return nil end; return a+b*256 end
    local function u32(i) local a,b,c,d=raw:byte(i,i+3); if not d then return nil end; return a+b*256+c*65536+d*16777216 end
    if #raw < 44 or raw:sub(1,4) ~= "RIFF" or raw:sub(9,12) ~= "WAVE" or u32(5)+8 ~= #raw then return end
    local pos, align, bits, rate, offset, count = 13
    while pos+7 <= #raw do
        local tag, len = raw:sub(pos,pos+3), u32(pos+4)
        local start = pos+8
        if start+len-1 > #raw then return end
        if tag == "fmt " then
            if align or len < 16 or u16(start) ~= 1 then return end
            local channels = u16(start+2)
            rate, bits, align = u32(start+4), u16(start+14), u16(start+12)
            if channels < 1 or channels > 2 or rate < 8000 or rate > 96000 or
               (bits ~= 16 and bits ~= 8) or align ~= channels*bits/8 or u32(start+8) ~= rate*align then return end
        elseif tag == "data" then
            if offset or len == 0 then return end
            offset, count = start-1, len
        end
        pos = start+len+(len%2)
    end
    if align and offset and count%align == 0 and pos == #raw+1 then return offset,count,bits end
end

local function read_audio_file(path, gain)
    local f = io.open(path, "rb")
    if not f then return end
    local raw = f:read(10*1024*1024+1)
    f:close()
    if not raw or #raw > 10*1024*1024 then return end
    local offset,count,bits = pcm_data(raw)
    if not offset then return end
    local ptr = kernel.GlobalAlloc(0, #raw)
    if ptr == nil then return end
    ffi.copy(ptr, raw, #raw)
    local bytes = ffi.cast("uint8_t*",ptr)
    if gain ~= 1 then
        if bits == 16 then
            local samples = ffi.cast("int16_t*",bytes+offset)
            for i=0,count/2-1 do samples[i] = tonumber(samples[i])*gain end
        else
            for i=offset,offset+count-1 do bytes[i] = 128+(tonumber(bytes[i])-128)*gain end
        end
    end
    return ptr
end

local function load_audio(force)
    if not ready then return end
    local key = sound .. "\0" .. custom_path .. "\0" .. tostring(volume)
    if warning_volume ~= volume or force then
        if warning_buffer ~= nil and warning_buffer ~= playing_buffer then kernel.GlobalFree(warning_buffer) end
        warning_buffer = nil
        warning_volume = volume
        if volume > 0 then warning_buffer = read_audio_file(script_path() .. "sounds/unconfirmed.wav", volume/100) end
    end
    if key == audio_key and not force then return end
    clear_cached_audio()
    audio_key = key
    if sound == "silent" or sound == "system" or volume == 0 then return end
    local path = script_path() .. "sounds/" .. sound .. ".wav"
    if sound:match("^voice_") then path = script_path() .. "voices/" .. sound .. ".wav" end
    if sound == "custom" then
        if not custom_path:match("^%a:[/\\]") or not custom_path:lower():match("%.wav$") then return end
        path = custom_path
    end
    audio_buffer = read_audio_file(path,volume/100)
end

local function play_audio(warning)
    if not ready or volume == 0 or (not warning and sound == "silent") then return end
    local ok, result = pcall(function()
        local old = playing_buffer
        local played
        local buffer = warning and warning_buffer or audio_buffer
        if warning and warning_buffer == nil then return false end
        if not warning and sound == "system" then
            played = winmm.PlaySoundW(wide("SystemAsterisk"), nil, 0x10003)
        elseif buffer ~= nil then
            played = winmm.PlaySoundW(buffer, nil, 7)
        else return false end
        if played ~= 0 then
            if not warning and sound == "system" then playing_buffer = nil else playing_buffer = buffer end
            if old ~= nil and old ~= playing_buffer and old ~= audio_buffer and old ~= warning_buffer then kernel.GlobalFree(old) end
            return true
        end
        return false
    end)
    if ok and result then obs.script_log(obs.LOG_INFO, warning and "ReplayNotify unconfirmed warning audio started" or "ReplayNotify audio started (direct)")
    else obs.script_log(obs.LOG_WARNING, "ReplayNotify audio unavailable; verify WAV and sound selection") end
end

local notify
local check_unconfirmed
local function cancel_warning()
    if warning_timer_active then obs.timer_remove(check_unconfirmed); warning_timer_active = false end
    pending_count = 0
end

check_unconfirmed = function()
    local count = pending_count
    cancel_warning()
    if enabled and notification_timing == "request" and (warn_hud or warn_sound) and count > 0 then
        obs.script_log(obs.LOG_INFO, "ReplayNotify WARNING: " .. count .. " save request(s) unconfirmed; check replay folder")
        if warn_sound then play_audio(true) end
        if warn_hud then notify(false, false, true) end
    end
end

local function arm_warning()
    if warning_timer_active then obs.timer_remove(check_unconfirmed) end
    pending_count = pending_count + 1
    warning_timer_active = true
    obs.timer_add(check_unconfirmed, warn_seconds*1000)
end

wide = function(s)
    local n = kernel.MultiByteToWideChar(65001, 0, s, -1, nil, 0)
    if n <= 0 then error("Unable to convert path to UTF-16") end
    local out = ffi.new("wchar_t[?]", n)
    if kernel.MultiByteToWideChar(65001, 0, s, -1, out, n) == 0 then error("Unable to convert path") end
    return out
end

-- OBS stores color picker values as 0xAABBGGRR.
local function rgb(value)
    local r = value % 256
    local g = math.floor(value / 256) % 256
    local b = math.floor(value / 65536) % 256
    return string.format("%02X%02X%02X", r, g, b)
end

notify = function(preview, requested, warning)
    if not ready then return end
    local exe = script_path() .. "ReplayNotify.exe"
    local file = io.open(exe, "rb")
    if not file then obs.script_log(obs.LOG_ERROR, "ReplayNotify.exe is missing next to this script"); return end
    file:close()
    -- Sound is played directly in OBS, never by the popup helper.
    local args = string.format('%d %s silent %s %d %s %s %s "" 0 %d %s %s', duration, corner,
        warning and "warning" or (preview and "preview" or "saved"), opacity, background, accent, foreground, popup_size, animation, monitor_choice)
    local ok, err = pcall(function()
        local code = tonumber(shell.ShellExecuteW(nil, wide("open"), wide(exe), wide(args), nil, 4))
        if code <= 32 then error("ShellExecuteW returned " .. tostring(code)) end
        obs.script_log(obs.LOG_INFO, warning and "Unconfirmed warning notification launched" or (preview and "Preview launched" or (requested and "Optimistic Replay saved notification launched (not confirmed)" or "Replay saved notification launched")))
    end)
    if not ok then obs.script_log(obs.LOG_ERROR, "Notification failed: " .. tostring(err)) end
end

local function on_event(event)
    if event == obs.OBS_FRONTEND_EVENT_REPLAY_BUFFER_SAVED and pending_count > 0 then
        pending_count = pending_count - 1
        if pending_count == 0 then cancel_warning() end
    end
    if enabled and notification_timing == "saved" and event == obs.OBS_FRONTEND_EVENT_REPLAY_BUFFER_SAVED then
        play_audio()
        if visual_enabled then notify(false, false) end
    end
end

local function on_hotkey(pressed)
    if not pressed or not obs.obs_frontend_replay_buffer_active() then return end
    local immediate = enabled and notification_timing == "request"
    if immediate then
        obs.script_log(obs.LOG_INFO, "ReplayNotify save requested (not yet confirmed)")
        play_audio()
        if warn_hud or warn_sound then arm_warning() end
    end
    obs.obs_frontend_replay_buffer_save()
    -- Launch the popup after dispatching the request, without waiting for confirmation.
    if immediate and visual_enabled then notify(false, true) end
end

function script_description()
    return "ReplayNotify v2.2 - replay notifications for OBS. Choose a settings section below."
end

function script_defaults(s)
    obs.obs_data_set_default_bool(s, "enabled", true)
    obs.obs_data_set_default_int(s, "duration", 3)
    obs.obs_data_set_default_string(s, "corner", "tr")
    obs.obs_data_set_default_bool(s, "sound", false)
    obs.obs_data_set_default_int(s, "opacity", 95)
    obs.obs_data_set_default_int(s, "background", 0xFF241C17)
    obs.obs_data_set_default_int(s, "accent", 0xFFA8E667)
    obs.obs_data_set_default_int(s, "foreground", 0xFFF9F6F4)
    obs.obs_data_set_default_string(s, "sound_choice", "digital")
    obs.obs_data_set_default_string(s, "custom_path", "")
    obs.obs_data_set_default_int(s, "volume", 50)
    obs.obs_data_set_default_int(s, "popup_size", 100)
    obs.obs_data_set_default_string(s, "animation", "none")
    obs.obs_data_set_default_bool(s, "visual_enabled", true)
    obs.obs_data_set_default_string(s, "audio_timing", "saved")
    obs.obs_data_set_default_bool(s, "warn_unconfirmed", true)
    obs.obs_data_set_default_int(s, "warn_seconds", 5)
    obs.obs_data_set_default_bool(s, "warn_sound", false)
    obs.obs_data_set_default_string(s, "monitor_choice", "primary")
    obs.obs_data_set_default_string(s, "settings_section", "general")
end

function script_update(s)
    enabled = obs.obs_data_get_bool(s, "enabled")
    duration = math.max(1, math.min(10, obs.obs_data_get_int(s, "duration")))
    corner = obs.obs_data_get_string(s, "corner")
    if corner ~= "tr" and corner ~= "tl" and corner ~= "br" and corner ~= "bl" then corner = "tr" end
    opacity = math.max(10, math.min(100, obs.obs_data_get_int(s, "opacity")))
    background = rgb(obs.obs_data_get_int(s, "background"))
    accent = rgb(obs.obs_data_get_int(s, "accent"))
    foreground = rgb(obs.obs_data_get_int(s, "foreground"))
    sound = obs.obs_data_get_string(s, "sound_choice")
    if not obs.obs_data_has_user_value(s, "sound_choice") and obs.obs_data_get_bool(s, "sound") then sound = "system" end
    if sound == "double" then sound = "digital" end
    if sound == "click" then sound = "digital" end
    local valid = {silent=true, system=true, pop=true, digital=true, glass=true, chime=true, custom=true}
    for _, choice in ipairs(voices) do valid[choice[1]] = true end
    if not valid[sound] then
        sound = "digital"
        obs.obs_data_set_string(s, "sound_choice", sound)
    end
    volume = math.max(0, math.min(100, obs.obs_data_get_int(s, "volume")))
    popup_size = math.max(75, math.min(150, obs.obs_data_get_int(s, "popup_size")))
    animation = obs.obs_data_get_string(s, "animation")
    if animation ~= "fade" and animation ~= "slide" then animation = "none" end
    custom_path = obs.obs_data_get_string(s, "custom_path")
    visual_enabled = obs.obs_data_get_bool(s, "visual_enabled")
    notification_timing = obs.obs_data_get_string(s,"audio_timing") == "request" and "request" or "saved"
    warn_hud = obs.obs_data_get_bool(s, "warn_unconfirmed")
    warn_sound = obs.obs_data_get_bool(s, "warn_sound")
    warn_seconds = math.max(5, math.min(30, obs.obs_data_get_int(s, "warn_seconds")))
    if not enabled or notification_timing ~= "request" or not (warn_hud or warn_sound) then cancel_warning() end
    monitor_choice = obs.obs_data_get_string(s,"monitor_choice") == "primary" and "primary" or "active"
    settings_section = obs.obs_data_get_string(s, "settings_section")
    if settings_section ~= "appearance" and settings_section ~= "sound" and settings_section ~= "warning" then
        settings_section = "general"
    end
    if settings_section == "warning" and notification_timing ~= "request" then
        settings_section = "general"
        obs.obs_data_set_string(s, "settings_section", "general")
    end
    if ready then load_audio(false) end
end

local property_sections = {
    general = {"enabled", "visual_enabled", "audio_timing", "immediate_note", "preview"},
    appearance = {"monitor_choice", "duration", "corner", "opacity", "background", "accent", "foreground", "popup_size", "animation"},
    sound = {"sound_choice", "volume", "sound_preview", "custom_path"},
    warning = {"warn_unconfirmed", "warn_sound", "warn_seconds", "warning_preview"}
}

local function populate_sections(p, immediate)
    local section = obs.obs_properties_get(p, "settings_section")
    obs.obs_property_list_clear(section)
    obs.obs_property_list_add_string(section, "General", "general")
    obs.obs_property_list_add_string(section, "Appearance", "appearance")
    obs.obs_property_list_add_string(section, "Sound", "sound")
    if immediate then obs.obs_property_list_add_string(section, "Save warning", "warning") end
end

local function set_section_visibility(p, section, selection, immediate, warning_enabled)
    if section == "warning" and not immediate then section = "general" end
    for category, names in pairs(property_sections) do
        for _, name in ipairs(names) do
            local show = section == category
            if name == "custom_path" then show = show and selection == "custom" end
            if name == "warn_seconds" or name == "warning_preview" then show = show and warning_enabled end
            if name == "immediate_note" then show = show and immediate end
            local property = obs.obs_properties_get(p, name)
            if property then obs.obs_property_set_visible(property, show) end
        end
    end
end

local function refresh_section(p, property, s)
    local immediate = obs.obs_data_get_string(s, "audio_timing") == "request"
    set_section_visibility(p, obs.obs_data_get_string(s, "settings_section"), obs.obs_data_get_string(s, "sound_choice"), immediate, obs.obs_data_get_bool(s, "warn_unconfirmed") or obs.obs_data_get_bool(s, "warn_sound"))
    return true
end

local function refresh_timing(p, property, s)
    local immediate = obs.obs_data_get_string(s, "audio_timing") == "request"
    populate_sections(p, immediate)
    if not immediate and obs.obs_data_get_string(s, "settings_section") == "warning" then
        obs.obs_data_set_string(s, "settings_section", "general")
    end
    return refresh_section(p, property, s)
end

function script_properties()
    local p = obs.obs_properties_create()
    local section = obs.obs_properties_add_list(p, "settings_section", "Settings section", obs.OBS_COMBO_TYPE_LIST, obs.OBS_COMBO_FORMAT_STRING)
    populate_sections(p, notification_timing == "request")
    obs.obs_property_set_modified_callback(section, refresh_section)
    obs.obs_properties_add_bool(p, "enabled", "Enable ReplayNotify")
    obs.obs_properties_add_bool(p, "visual_enabled", "Show visual popup")
    local timing = obs.obs_properties_add_list(p, "audio_timing", "Notification timing", obs.OBS_COMBO_TYPE_LIST, obs.OBS_COMBO_FORMAT_STRING)
    obs.obs_property_list_add_string(timing, "Normal / Confirmed (works with existing OBS hotkey)", "saved")
    obs.obs_property_list_add_string(timing, "Immediate request (use ReplayNotify hotkey)", "request")
    obs.obs_property_set_modified_callback(timing, refresh_timing)
    -- Use rich text with a soft amber rather than OBS's theme-defined warning color.
    local note_color = "#D69A40"
    if obs.obs_frontend_is_theme_dark then
        local ok, dark = pcall(obs.obs_frontend_is_theme_dark)
        if ok then note_color = dark and "#FFB74D" or "#925500" end
    end
    local note_text = '<span style="color:' .. note_color .. '"><b>Immediate mode</b> shows Replay saved immediately, before OBS confirms. This is not proof that a file was saved. The warning HUD is enabled by default; enable warning audio in Save warning for exclusive fullscreen.</span>'
    local note = obs.obs_properties_add_text(p, "immediate_note", note_text, obs.OBS_TEXT_INFO)
    if obs.obs_property_text_set_info_word_wrap then obs.obs_property_text_set_info_word_wrap(note, true) end
    local warning_setting = obs.obs_properties_add_bool(p, "warn_unconfirmed", "Show warning HUD")
    obs.obs_property_set_modified_callback(warning_setting, refresh_section)
    local warning_audio = obs.obs_properties_add_bool(p, "warn_sound", "Play warning sound")
    obs.obs_property_set_modified_callback(warning_audio, refresh_section)
    obs.obs_properties_add_int(p, "warn_seconds", "Unconfirmed warning timeout (seconds)", 5, 30, 1)
    obs.obs_properties_add_button(p, "warning_preview", "Preview warning", function()
        if warn_sound then load_audio(true); play_audio(true) end
        if warn_hud then notify(false, false, true) end
        return false
    end)
    local mon = obs.obs_properties_add_list(p, "monitor_choice", "Popup monitor", obs.OBS_COMBO_TYPE_LIST, obs.OBS_COMBO_FORMAT_STRING)
    obs.obs_property_list_add_string(mon,"Active monitor","active")
    obs.obs_property_list_add_string(mon,"Primary monitor","primary")
    obs.obs_properties_add_int(p, "duration", "Duration (seconds)", 1, 10, 1)
    local c = obs.obs_properties_add_list(p, "corner", "Position", obs.OBS_COMBO_TYPE_LIST, obs.OBS_COMBO_FORMAT_STRING)
    obs.obs_property_list_add_string(c, "Top right", "tr")
    obs.obs_property_list_add_string(c, "Top left", "tl")
    obs.obs_property_list_add_string(c, "Bottom right", "br")
    obs.obs_property_list_add_string(c, "Bottom left", "bl")
        obs.obs_properties_add_int_slider(p, "opacity", "Opacity (%)", 10, 100, 1)
    obs.obs_properties_add_color(p, "background", "Background color")
    obs.obs_properties_add_color(p, "accent", "Checkmark / border color")
    obs.obs_properties_add_color(p, "foreground", "Text color")
    obs.obs_properties_add_int_slider(p, "popup_size", "Notification size (%)", 75, 150, 5)
    local anim = obs.obs_properties_add_list(p, "animation", "Animation", obs.OBS_COMBO_TYPE_LIST, obs.OBS_COMBO_FORMAT_STRING)
    obs.obs_property_list_add_string(anim, "None (lowest overhead)", "none")
    obs.obs_property_list_add_string(anim, "Fade", "fade")
    obs.obs_property_list_add_string(anim, "Slide + fade", "slide")
    local choices = obs.obs_properties_add_list(p, "sound_choice", "Notification sound", obs.OBS_COMBO_TYPE_LIST, obs.OBS_COMBO_FORMAT_STRING)
    obs.obs_property_list_add_string(choices, "None", "silent")
    obs.obs_property_list_add_string(choices, "Windows notification", "system")
    obs.obs_property_list_add_string(choices, "Soft pop", "pop")
    obs.obs_property_list_add_string(choices, "Digital confirmation", "digital")
    obs.obs_property_list_add_string(choices, "Glass bell", "glass")
    obs.obs_property_list_add_string(choices, "Smooth chime", "chime")
    for _, choice in ipairs(voices) do
        if voice_exists(choice[1]) or sound == choice[1] then
            obs.obs_property_list_add_string(choices, choice[2], choice[1])
        end
    end
    obs.obs_property_list_add_string(choices, "Custom WAV", "custom")
    obs.obs_property_set_modified_callback(choices, refresh_section)
    obs.obs_properties_add_int_slider(p, "volume", "WAV sound volume (%)", 0, 100, 1)
    obs.obs_properties_add_button(p, "sound_preview", "Preview sound only", function() load_audio(true); play_audio(); return false end)
    obs.obs_properties_add_path(p, "custom_path", "Custom sound (WAV)", obs.OBS_PATH_FILE, "WAV audio (*.wav)", nil)
    obs.obs_properties_add_button(p, "preview", "Test notification", function() load_audio(true); play_audio(); if visual_enabled then notify(true) end; return false end)
    set_section_visibility(p, settings_section, sound, notification_timing == "request", warn_hud or warn_sound)
    return p
end

function script_load(s)
    ready = setup()
    if ready and obs.OBS_FRONTEND_EVENT_REPLAY_BUFFER_SAVED ~= nil then
        script_update(s)
        obs.obs_frontend_add_event_callback(on_event)
        loaded = true
        hotkey_id = obs.obs_hotkey_register_frontend("replaynotify.save", "ReplayNotify: Save Replay", on_hotkey)
        local saved = obs.obs_data_get_array(s, "replaynotify_hotkey")
        obs.obs_hotkey_load(hotkey_id, saved)
        obs.obs_data_array_release(saved)
        obs.script_log(obs.LOG_INFO, "ReplayNotify v2.2 loaded")
    else
        obs.script_log(obs.LOG_ERROR, "Replay Notify requires an OBS build with the replay saved event")
    end
end

function script_save(s)
    if hotkey_id ~= nil then
        local saved = obs.obs_hotkey_save(hotkey_id)
        obs.obs_data_set_array(s,"replaynotify_hotkey",saved)
        obs.obs_data_array_release(saved)
    end
end

function script_unload()
    cancel_warning()
    if loaded then obs.obs_frontend_remove_event_callback(on_event) end
    if hotkey_id ~= nil then obs.obs_hotkey_unregister(hotkey_id); hotkey_id = nil end
    if ready then
        clear_cached_audio()
        if warning_buffer ~= nil and warning_buffer ~= playing_buffer then kernel.GlobalFree(warning_buffer) end
        warning_buffer = nil
        if playing_buffer ~= nil then
            if winmm.PlaySoundW(nil,nil,0) ~= 0 then kernel.GlobalFree(playing_buffer) end
            playing_buffer = nil
        end
    end
    ready = false
    loaded = false
end





