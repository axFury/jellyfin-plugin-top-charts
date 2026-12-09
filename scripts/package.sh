#!/usr/bin/env bash
set -euo pipefail

PROJECT="Jellyfin.Plugin.TopCharts"
VERSION="0.3.0"
GUID="a2b1d5e8-6f43-4c79-9e2a-1b7c8d4f6035"
TARGET_ABI="12.0.0.0"

OUTPUT_DIR="artifacts"
PACKAGE_DIR="$OUTPUT_DIR/package"
ZIP_NAME="$PROJECT-$VERSION.zip"

rm -rf "$PACKAGE_DIR"
mkdir -p "$PACKAGE_DIR"

echo "=== Publishing Jellyfin Top Charts ==="

dotnet publish "$PROJECT/$PROJECT.csproj" \
    --configuration Release \
    --framework net10.0 \
    --no-self-contained \
    --output "$PACKAGE_DIR"

rm -f "$PACKAGE_DIR"/*.pdb

cat > "$PACKAGE_DIR/meta.json" <<META
{
  "guid": "$GUID",
  "name": "Jellyfin Top Charts",
  "version": "$VERSION",
  "targetAbi": "$TARGET_ABI",
  "status": "Active",
  "autoUpdate": true,
  "owner": "axFury",
  "category": "General",
  "overview": "Netflix weekly country charts matched to your Jellyfin library.",
  "description": "Adds authenticated Netflix chart endpoints enriched with the movies and series available in your Jellyfin library."
}
META

rm -f "$OUTPUT_DIR/$ZIP_NAME"
(
    cd "$PACKAGE_DIR"
    zip -r "../$ZIP_NAME" .
)

echo ""
echo "Package created: $OUTPUT_DIR/$ZIP_NAME"
echo "=== Package contents ==="
unzip -l "$OUTPUT_DIR/$ZIP_NAME"
