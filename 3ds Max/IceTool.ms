-- 🔧 Path otomatis mengikuti lokasi script
thisScriptPath = getSourceFileName()
thisScriptDir  = getFilenamePath thisScriptPath
packerDllPath  = thisScriptDir + "IceTool.dll"
packerClassName = "UILogic"

if not (doesFileExist packerDllPath) then
(
    messageBox ("❌ File DLL tidak ditemukan:\n" + packerDllPath) title:"DLL Missing"
)
else
(
    format "✅ IceTool.dll ditemukan di: %\n" packerDllPath
)

-- ======================================================================
-- 1.  BRIDGE FUNCTION KE C#
-- ======================================================================

fn PackIceFileFromUI =
(
    if IcePackerUI.edtPath.text == "" do
    (
        messageBox "Silakan pilih file AQM terlebih dahulu." title:"Error"
        return false
    )

    local inputFilePath = IcePackerUI.edtPath.text
    local outputFolder  = getFilenamePath inputFilePath
    local rawFilename   = IcePackerUI.edtFilename.text
    local compress      = true  -- selalu pakai kompresi, sesuai V4

    -- Default output filename jika kosong
	if rawFilename == "" then rawFilename = getFilenameFile inputFilePath

	-- Hapus ekstensi .ice jika ada
	rawFilename = getFilenameFile rawFilename

    -- Load DLL
    local UILogicClass
    try
    (
        dotNet.LoadAssembly packerDllPath
        UILogicClass = dotNetClass packerClassName
    )
    catch
    (
        messageBox ("Gagal memuat C# DLL!\n\n" + getCurrentException() as string) title:"DLL Load Error"
        IcePackerUI.lblStatus.text = "Status: ❌ Gagal memuat DLL"
        return false
    )

    -- Parameter whitelist kosong
    local dotNetGroupList = dotNet.ValueToDotNetObject #() (dotNetClass "System.String[]")

    local success = false
    try
    (
        -- Generate nama file output unik
        local outputFilePath = UILogicClass.GetUniqueIceFileName outputFolder rawFilename

        -- Panggil DLL dengan nama output unik
        UILogicClass.packIceFromDirectoryToFileMaxScript outputFolder dotNetGroupList false compress false outputFilePath
        success = true
    )
    catch
    (
        messageBox ("Packing Failed!\n\n" + getCurrentException() as string) title:"Packing Error"
        IcePackerUI.lblStatus.text = "Status: ❌ Packing Gagal"
    )

    if success do
    (
        IcePackerUI.lblStatus.text = "Status: ✅ Packing Selesai!"
        windows.processPostedMessages()
        messageBox ("Packing Done!\nFile disimpan di:\n" + outputFilePath) title:"ZamboniMax"
    )

    return success
)

-- ======================================================================
-- 2.  ANTARMUKA PENGGUNA (UI ROLLOUT)
-- ======================================================================

rollout IcePackerUI "ZamboniMzx - ICE V4 Packer Tool" width:430 height:240
(
    groupBox grpSource "Source Folder" pos:[10,10] width:410 height:65
    label lblPath "Directory:" pos:[20,30]
    editText edtPath "" pos:[80,28] width:250 toolTip:"Folder sumber berisi file yang akan dipack."
    button btnBrowse "Browse..." pos:[340,26] width:70 height:22

    groupBox grpOutput "Output" pos:[10,80] width:410 height:55
    label lblOutput "Output Filename:" pos:[20,100]
    editText edtFilename "" pos:[120,98] width:290 toolTip:"Nama file .ice output (kosongkan untuk nama otomatis)."

    groupBox grpOptions "Packing Options" pos:[10,140] width:410 height:65
    checkbox chkCompress "Enable Compression (Wajib untuk V4)" pos:[20,160] checked:true enabled:false

    button btnPack "▶ START PACKING PROCESS" pos:[10,210] width:410 height:28
    label lblStatus "Status: Ready." pos:[15,245] width:400 color:(color 40 120 255)

    ----------------------------------------------------------------------
    --  Event Handler
    ----------------------------------------------------------------------
    on btnBrowse pressed do
    (
        local fileDialog = dotNetObject "System.Windows.Forms.OpenFileDialog"
        fileDialog.Title = "Pilih file AQM untuk di-extract"
        fileDialog.Filter = "AQM Files (*.aqm)|*.aqm|All Files (*.*)|*.*"
        fileDialog.Multiselect = false

        if fileDialog.ShowDialog() == (dotNetClass "System.Windows.Forms.DialogResult").OK do
            edtPath.text = fileDialog.FileName
    )

    on btnPack pressed do
    (
        lblStatus.text = "Status: Memulai proses packing..."
        windows.processPostedMessages()
        PackIceFileFromUI()
    )
)

-- ======================================================================
-- 3.  LAUNCH UI
-- ======================================================================

if (IcePackerUI != undefined) do destroyDialog IcePackerUI
createDialog IcePackerUI style:#(#style_titlebar, #style_sysmenu, #style_resizing)
