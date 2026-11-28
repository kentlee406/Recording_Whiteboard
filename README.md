# 銀幕錄影白板工具

> 一款 Windows 桌面工具，結合銀幕錄影（含系統音訊）與互動白板，讓您在錄影時即時標注重點。

> **最後更新：** 2026-11-28 21:05

---

## ⬇️ 立即下載執行檔

[![GitHub Release](https://img.shields.io/github/v/release/kentlee406/Recording_Whiteboard?label=最新版本&color=blue)](https://github.com/kentlee406/Recording_Whiteboard/releases/latest)

| 檔案 | 下載 | 說明 |
|------|------|------|
| **Recording_Whiteboard.exe** | [下載（約 111 MB）](https://github.com/kentlee406/Recording_Whiteboard/releases/latest/download/Recording_Whiteboard.exe) | 主程式，自包含 .NET，Windows x64 |
| **ffmpeg.exe** | [官方下載 →](https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip)　或　`winget install Gyan.FFmpeg` | 錄影後轉為 MP4 所需（需手動放置） |

> 💡 **主程式無需安裝**，下載後直接雙擊執行。  
> 若要將錄影自動轉成 **MP4**，需額外放置 `ffmpeg.exe`，請見下方安裝說明。  
> Windows SmartScreen 若出現「不明發行者」警告，請點選「**其他資訊**」→「**仍要執行**」。

---

## 解決什麼問題

Windows 內建的 Xbox Game Bar 錄影功能無法同時疊加白板標注。
本工具讓使用者在錄影的同時，以畫筆、形狀、文字即時在螢幕上標注，
所有白板內容都會被錄製到影片中。

---

## 功能特色

| 功能 | 說明 |
|------|------|
| 🔴 銀幕錄影 | 錄製整個主螢幕（預設）或自選範圍，含所有開啟視窗 |
| 🔊 系統音訊 | 透過 WASAPI Loopback 錄製喇叭播放的聲音 |
| 🎤 麥克風 | WaveIn 擷取麥克風並與系統音混音 |
| ✏️ 畫筆工具 | 自由手繪線條 |
| ／ 直線工具 | 繪製直線 |
| ▭ 矩形工具 | 繪製矩形框 |
| ⬭ 橢圓工具 | 繪製橢圓形 |
| T 文字工具 | 在畫面上加入文字 |
| ⌫ 橡皮擦 | 擦除白板內容 |
| 🎨 顏色選擇 | 自訂畫筆顏色 |
| 粗細調整 | 調整線條粗細 1–20 px |
| 復原 | Ctrl+Z 復原上一步 |

**相比 Windows 內建錄影：** 多了即時白板標注功能，適合教學、演示、會議記錄。

---

## 使用方式

### 安裝

**方法一（推薦）：直接使用自包含 EXE**

1. 從上方表格下載 `Recording_Whiteboard.exe`，存放至任意資料夾（例如 `C:\Tools\Whiteboard\`）
2. 雙擊執行，Windows 若彈出 SmartScreen 警告，點選「其他資訊」→「仍要執行」
3. 若出現「允許此應用程式存取您的麥克風？」提示，請選擇**允許**

**（建議）加入 ffmpeg 以支援 MP4 輸出：**

選擇以下任一方式取得 `ffmpeg.exe`：

- **方式 A — winget（最簡單）：**
  ```
  winget install Gyan.FFmpeg
  ```
  安裝後程式會自動在系統 PATH 找到 ffmpeg，無需額外設定。

- **方式 B — 手動下載（64 位元，推薦）：**

  | 來源 | 連結 | 備註 |
  |------|------|------|
  | gyan.dev | [ffmpeg-release-essentials.zip](https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip) | 官方推薦，約 80 MB |
  | BtbN GitHub | [ffmpeg-master-latest-win64-gpl.zip](https://github.com/BtbN/FFmpeg-Builds/releases/latest/download/ffmpeg-master-latest-win64-gpl.zip) | 每日最新建置，約 120 MB |

  下載後解壓縮，將 `bin\ffmpeg.exe` 複製到與 `Recording_Whiteboard.exe` **相同的資料夾**。

- **方式 C — 手動下載（32 位元）：**

  > ⚠️ 本程式（`Recording_Whiteboard.exe`）為 **Windows x64**，建議優先使用 64 位元 ffmpeg。  
  > 若系統限制必須使用 32 位元，可從以下來源取得：

  | 來源 | 連結 | 備註 |
  |------|------|------|
  | gyan.dev | [ffmpeg-release-essentials.zip（32 位元）](https://www.gyan.dev/ffmpeg/builds/packages/) | 前往頁面選擇 `win32` 版本 |
  | BtbN GitHub | [ffmpeg-master-latest-win32-gpl.zip](https://github.com/BtbN/FFmpeg-Builds/releases/latest/download/ffmpeg-master-latest-win32-gpl.zip) | 每日最新建置 |

  同樣解壓縮後，將 `bin\ffmpeg.exe` 複製到與 `Recording_Whiteboard.exe` 相同的資料夾。

放置後資料夾結構如下：
  ```
  C:\Tools\Whiteboard\
  ├── Recording_Whiteboard.exe
  └── ffmpeg.exe
  ```

> ⚠️ 未放置 ffmpeg.exe 時，錄影仍可正常執行，但輸出格式為 **AVI**（較大），不會自動轉為 MP4。

**方法二：自行從原始碼建置**

```
# 需要 .NET 10 SDK
git clone https://github.com/kentlee406/Recording_Whiteboard.git
cd Recording_Whiteboard
git lfs pull          # 下載 ffmpeg.exe（需 Git LFS）
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
# 輸出：bin\Release\net10.0-windows\win-x64\publish\Recording_Whiteboard.exe
```

## 錄影（作品展示）

- [作品展示錄影](https://drive.google.com/file/d/15Lom7NILnBQbBKoNpOBUx8JNNu89hZIY/view?usp=sharing)

### 操作流程

1. **設定存放路徑**
   - 程式啟動後下方欄位顯示上次設定的路徑（預設為「我的影片」）
   - 點選「📁 瀏覽」可更改存放資料夾

2. **開始錄影**
   - 點選「🔴 開始錄影」，自動產生檔名並開始錄製
   - 路徑欄位顯示完整存檔路徑，計時器開始計時

3. **使用白板**
   - 點選「🖊 白板工具」開啟全螢幕透明白板覆蓋層
   - 在左側工具列選擇工具（游標 / 畫筆 / 直線 / 矩形 / 橢圓 / 文字 / 橡皮擦）
   - 選擇顏色和線條粗細
   - 選擇非「游標」工具後，直接在螢幕上繪製（標注會出現在錄影畫面中）
   - 選擇「游標」模式可切換回正常操作電腦，白板標注保持可見
   - Ctrl+Z 復原，「清除」按鈕清除所有標注

4. **停止錄影**
   - 點選「⬛ 停止錄影」
   - 程式詢問是否開啟儲存資料夾

### 輸出格式
- 最終格式：MP4（H.264 影像 + AAC 音訊）
- 錄製暫存格式：AVI（MJPEG 影像 + PCM 音訊），停止後自動轉碼並刪除
- 影格率：15 fps
- 音訊：系統音訊 + 麥克風混音，44100 或 48000 Hz 立體聲 16-bit

### 音訊設定（重要）

#### 系統音訊（喇叭/耳機播放的聲音）
- 使用 Windows WASAPI Loopback 錄製，**不需要額外設定**
- 若系統完全靜音（音量為 0），錄製結果為靜音

#### 麥克風
1. 確認麥克風已連接並在裝置管理員中正常運作
2. 開啟 Windows **設定 → 系統 → 音效 → 輸入**，確認預設輸入裝置為您要使用的麥克風
3. 若彈出「允許此應用程式存取您的麥克風」提示，請點選**允許**
4. 若麥克風無法錄製，程式會以彈窗提示錯誤原因，錄影仍會繼續（僅系統音訊）

---

## 技術選型

| 項目 | 選擇 | 原因 |
|------|------|------|
| 語言 | C# | Windows 生態系最成熟，WinForms 設計器支援好 |
| 框架 | .NET 10 + WinForms | 原生 Windows UI，可編譯為單一 EXE |
| 音訊擷取 | NAudio (WASAPI Loopback) | 錄製系統播放聲音，不需特殊驅動 |
| 錄製暫存編碼 | SharpAVI | 使用 MJPEG AVI 作為錄製暫存格式 |
| 最終影片轉碼 | 專案內 FFmpeg 9.0.2 | 將暫存 AVI 自動轉為 H.264/AAC MP4 |
| 銀幕擷取 | GDI BitBlt (Graphics.CopyFromScreen) | 原生 Windows API，穩定、無需驅動 |
| 透明覆蓋 | WS_EX_TRANSPARENT + WH_MOUSE_LL 全局滑鼠鈎 | 白板視窗永遠穿透，繪圖透過鈎獨立擷取不受 Z-order 影響 |

---

## 開發過程

本專案以 **GitHub Copilot Agent (Claude)** 開發。

**使用 AI 解決的問題：**
1. **透明白板覆蓋視窗**：需要讓白板視窗「可見但不阻擋滑鼠點擊」。AI 建議使用 `WS_EX_TRANSPARENT` 旗標，透過 P/Invoke 動態切換，配合獨立的工具列浮動視窗解決點擊穿透問題。
2. **音訊同步**：SharpAVI 影格率固定，NAudio 音訊資料量不固定。AI 建議使用 `ConcurrentQueue` 緩衝，每幀寫入時排空佇列，空佇列時補靜音維持同步。
3. **底部向上的 AVI 影格格式**：AVI 影片格式要求點陣圖由下至上排列，AI 提示在複製 BitmapData 時需反轉 Y 軸。

**給想自己動手做的人：**
- NAudio 的 `WasapiLoopbackCapture` 需要有音訊輸出才能啟動，若系統靜音可能無法錄製
- SharpAVI 的 MJPEG 壓縮需要系統安裝 JPEG 編解碼器（Windows 內建即有）
- `TransparencyKey` 顏色不能使用純黑 `(0,0,0)`，建議用 `(1,0,1)` 等極近似色避免衝突
- FFmpeg 轉碼需要在程式目錄放置 `ffmpeg.exe`，建議使用靜態編譯版本
---

## 資源與權限

| 資源 | 用途 | 備註 |
|------|------|------|
| 主螢幕畫面 | 錄製影片內容 | 唯讀，不傳送至任何伺服器 |
| 系統音訊輸出 | 錄製音效到影片 | 透過 WASAPI Loopback，唯讀 |
| 本機磁碟 (使用者選擇路徑) | 儲存 MP4 影片 | 最終檔案僅寫入使用者指定的路徑；暫存 AVI 轉碼成功後刪除 |

**不會連線任何網路**。所有資料均留在本機。

---

## ❓ 常見問題

### 🔴 錄影錯誤：「無法錄製麥克風 (BadDeviceId calling waveInOpen)」

啟動錄影時若出現以下視窗：

> **錄影錯誤**  
> 無法錄製麥克風 (請至 Windows 設定 → 隱私 → 麥克風，確認允許桌面應用程式存取): BadDeviceId calling waveInOpen

**原因：** Windows 隱私設定未允許桌面應用程式存取麥克風。

**解決步驟：**
1. 開啟 **Windows 設定**（Win + I）
2. 前往 **隱私權與安全性 → 麥克風**
3. 確認「**允許應用程式存取您的麥克風**」已開啟
4. 確認「**允許桌面應用程式存取您的麥克風**」已開啟
5. 重新啟動本程式

> 💡 此錯誤不影響系統音訊錄製，點選「確定」後錄影仍會繼續，但不含麥克風聲音。

