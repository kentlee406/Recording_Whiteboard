# 銀幕錄影白板工具 (Screen Recording Whiteboard Tool)

## 專案目標
開發 Windows 桌面應用程式，提供銀幕錄影（含系統音訊）與互動式白板工具，
最終編譯為獨立 EXE 執行檔，無需安裝額外元件。

## 技術架構
- **語言/框架**: C# / .NET 10 / Windows Forms
- **錄影引擎**: NAudio (系統音訊擷取) + SharpAVI (AVI 暫存編碼) + FFmpeg (MP4 最終轉碼)
- **白板機制**: 全螢幕透明 WS_EX_TRANSPARENT 覆蓋視窗

## 主要指令

### 建置
```
dotnet build
```

### 執行
```
dotnet run
```

### 發布（單一 EXE）
```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```
輸出位於 `bin\Release\net10.0-windows\win-x64\publish\`

### 清理
```
dotnet clean
```

## 安全規則（強制）

1. **禁止輸出機密**：不可印出、記錄或寫入任何 token、API Key、密碼或任何認證資訊。
2. **環境變數保護**：所有機密資料一律放在 `.env` 或系統鑰匙圈；`.env` 已加入 `.gitignore`，不得 commit。
3. **唯讀原則**：讀取其他工具的設定或登入資訊時，只能讀取，不可修改。
4. **逾時保護**：執行外部指令或網路連線時，必須設定逾時；資料讀取失敗時顯示原因，不可讓程式當掉或卡住。
5. **輸入驗證**：不將使用者輸入直接拼接進任何系統指令或 SQL 語句。
6. **權限確認**：不預設跳過任何權限確認對話框。
7. **資料來源揭露**：讀取哪些系統資源（音訊設備、螢幕）皆須在 README 中說明。

## 專案結構
```
Recording_Whiteboard/
├── Program.cs              # 程式進入點
├── Form1.cs                # 主控制面板
├── Form1.Designer.cs       # 主視窗設計
├── ScreenRecorder.cs       # 銀幕錄影核心（NAudio + SharpAVI）
├── WhiteboardCanvas.cs     # 透明全螢幕白板覆蓋視窗
├── WhiteboardToolbar.cs    # 白板工具列浮動視窗
├── DrawingObjects.cs       # 繪圖物件定義
├── TextInputDialog.cs      # 文字輸入對話框
├── CLAUDE.md               # 本檔案
├── README.md               # 使用說明
├── .gitignore              # 排除機密與暫存檔案
└── Recording_Whiteboard.csproj
```
