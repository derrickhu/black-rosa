#!/bin/bash
# 用团结编辑器自带的 Roslyn 编译一遍脚本，做离线语法/类型检查（含微信 + 零 Wx.dll 抖音双目标编译）。
# Unity MCP 连不上时靠这个提前抓编译错，省去来回开编辑器。
#   bash docs/prompt/runtime/csharp_check.sh
set -u
E=/Applications/Tuanjie/Hub/Editor/2022.3.62t8/Tuanjie.app/Contents
REPO="$(cd "$(dirname "$0")/../../.." && pwd)"
PUBLISH_SDK="$REPO/../publish_sdk/packages/sdk-unity"
OUT=$(mktemp -d)
trap 'rm -rf "$OUT"' EXIT

# macOS 自带 bash 3.2 没有 mapfile，走 csc 的 @响应文件。
# 不要引 Managed/UnityEngine.dll 那个门面，它和拆分模块里的类型重名会报 CS0433。
for d in "$E/Managed/UnityEngine"/*.dll; do echo "-r:$d"; done > "$OUT/refs.rsp"
{
  echo "-r:$E/NetStandard/ref/2.1.0/netstandard.dll"
  echo "-r:$REPO/Library/ScriptAssemblies/UnityEngine.UI.dll"
} >> "$OUT/refs.rsp"

fail=0

run() {
  label="$1"; shift
  echo "=== $label ==="
  "$E/NetCoreRuntime/dotnet" "$E/DotNetSdkRoslyn/csc.dll" \
    -nologo -nostdlib+ -noconfig -target:library -langversion:9.0 \
    -define:UNITY_2022_3_OR_NEWER -warn:0 \
    -out:"$OUT/$label.dll" "@$OUT/refs.rsp" "$@"
  code=$?
  [ $code -ne 0 ] && fail=1
  echo "--- $label 退出码 $code ---"
}

# 0. 先编译 com.gp.publish-sdk 基础运行时（零 Wx.dll 引用）
PUB_REF=""
if [ -d "$PUBLISH_SDK/Runtime" ]; then
  find "$PUBLISH_SDK/Runtime" -name "*.cs" ! -path "*/WeChat/*" > "$OUT/pubsdk.rsp"
  run pubsdk "@$OUT/pubsdk.rsp"
  if [ -f "$OUT/pubsdk.dll" ]; then
    PUB_REF="-r:$OUT/pubsdk.dll"
  fi
fi

# 1. 默认运行时（Editor / 无 Wx.dll 交叉污染基线）
find "$REPO/Assets/Scripts" -name "*.cs" > "$OUT/runtime.rsp"
run runtime $PUB_REF "@$OUT/runtime.rsp"

# 2. 独立抖音目标编译（DOUYIN_MINIGAME;UNITY_WEBGL;UNITY_MINIGAME，零 Wx.dll 引用）
run runtime_douyin -define:DOUYIN_MINIGAME -define:UNITY_WEBGL -define:UNITY_MINIGAME $PUB_REF "@$OUT/runtime.rsp"

# 2b. 独立微信目标编译（WECHAT_WASM_SDK;UNITY_MINIGAME;WEIXINMINIGAME，引用 Wx.dll + wx-runtime-editor.dll）
if [ -f "$REPO/Library/ScriptAssemblies/Wx.dll" ]; then
  PUB_WX_REF=""
  if [ -f "$REPO/Library/ScriptAssemblies/Gp.PublishSdk.WeChat.dll" ]; then
    PUB_WX_REF="-r:$REPO/Library/ScriptAssemblies/Gp.PublishSdk.WeChat.dll"
  fi
  WX_RT_REF=""
  for wdll in "$REPO/Packages/com.qq.weixin.minigame/Runtime/Plugins/wx-runtime-editor.dll" \
              "$REPO/Packages/com.qq.weixin.minigame/Runtime/Plugins/LitJson.dll"; do
    [ -f "$wdll" ] && WX_RT_REF="$WX_RT_REF -r:$wdll"
  done
  run runtime_wechat \
    -define:WECHAT_WASM_SDK -define:UNITY_WEBGL -define:UNITY_MINIGAME -define:WEIXINMINIGAME \
    -r:"$REPO/Library/ScriptAssemblies/Wx.dll" $WX_RT_REF $PUB_WX_REF $PUB_REF "@$OUT/runtime.rsp"
fi

# 3. 通用 Editor 工具（排除平台专属 WeChat / Douyin 目录）
find "$REPO/Assets/Editor" -name "*.cs" ! -path "*/WeChat/*" ! -path "*/Douyin/*" > "$OUT/editor.rsp"
run editor -r:"$OUT/runtime.dll" $PUB_REF "@$OUT/editor.rsp"

# 4. 抖音 Editor 导出器（DyMiniGame.cs，使用本机缓存 TTSDK 校验零编译错）
TTSDK_DIR="$(ls -d "$HOME/.config/minigame-export/sdks"/com.bytedance.starksdk-* 2>/dev/null | sort | tail -n 1)"
if [ -n "$TTSDK_DIR" ] && [ -f "$TTSDK_DIR/Editor/Tool/ttsdk_tools.dll" ]; then
  find "$REPO/Assets/Editor/Douyin" -name "*.cs" > "$OUT/editor_dy.rsp"
  run editor_douyin \
    -define:DOUYIN_MINIGAME -define:TUANJIE_1_5_OR_NEWER \
    -r:"$E/NetStandard/compat/2.1.0/shims/netfx/mscorlib.dll" \
    -r:"$E/NetStandard/compat/2.1.0/shims/netfx/System.dll" \
    -r:"$OUT/runtime_douyin.dll" -r:"$OUT/editor.dll" $PUB_REF \
    -r:"$TTSDK_DIR/Editor/Tool/ttsdk_tools.dll" \
    -r:"$TTSDK_DIR/Editor/Tool/com.bytedance.ttsdk.base-editor.dll" \
    "@$OUT/editor_dy.rsp"
else
  echo "跳过 editor_douyin：未检出缓存 TTSDK"
fi

# 5. .jslib Emscripten 依赖防裁剪门禁
VERIFY_JS="/Users/rosa/rosa_games/game-skills/skills/10-dev/04-platform/wechat-minigame-export/scripts/verify_minigame_export.mjs"
if [ -f "$VERIFY_JS" ]; then
  echo "=== .jslib 静态审计 ==="
  node "$VERIFY_JS" --project "$REPO" --jslib-only || fail=1
fi

# 6. 字体是按工程字表子集化的，加了新中文不重建就会在真机上渲染成空白 ——
# 编辑器里有系统字体回落，看不出来，所以只能靠这一步拦。
echo "=== 字表覆盖 ==="
if [ -x "$REPO/.venv-mock/bin/python" ]; then
  "$REPO/.venv-mock/bin/python" "$REPO/docs/prompt/runtime/build_font.py" --check || fail=1
  echo "=== 标签字宽 ==="
  "$REPO/.venv-mock/bin/python" "$REPO/docs/prompt/runtime/check_text_fit.py" || true
else
  echo "跳过：缺 .venv-mock（需要 fontTools）"
fi

echo "=== 广告位核对 ==="
python3 - "$REPO" <<'PY' || fail=1
import pathlib, re, sys
root = pathlib.Path(sys.argv[1])
ad_text = (root / "Assets/Scripts/Platform/AdStub.cs").read_text(encoding="utf-8")
unit_body = ad_text.split("static string UnitOf", 1)[1].split("public static bool HasUnit", 1)[0]
mapped = set(re.findall(r'case\s+"([^"]+)"', unit_body))
used = set()
for p in (root / "Assets/Scripts").rglob("*.cs"):
    for m in re.finditer(r'AdStub\.Reward\(\s*"([^"]+)"', p.read_text(encoding="utf-8")):
        used.add(m.group(1))
missing = sorted(used - mapped)
if missing:
    print("未配置广告 ID 的 slot:", ", ".join(missing))
    sys.exit(1)
print(f"全部 {len(used)} 个显式广告 slot 均有广告位映射")
PY

exit $fail
