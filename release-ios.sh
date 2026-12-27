#!/bin/bash
# release-ios.sh TAG: attaches the exported Xcode project to a draft GitHub release and starts the TestFlight upload.
# Export first: ./unity.sh Ios ios
set -e; T=${1:?tag}; R=dxqxwm6ctk-spec/emberfin; rm -rf Build/iOS/pack; mkdir -p Build/iOS/pack
tar -czf Build/iOS/pack/xcode-project.tgz -C Build/iOS --transform 's,^Emberfin,iOS,' --exclude='*BurstDebug*' Emberfin
ls -la Build/iOS/pack; gh release view "$T" -R $R >/dev/null 2>&1 || gh release create "$T" -R $R --draft --title "iOS $T" --notes "Xcode project for the TestFlight job."
gh release upload "$T" Build/iOS/pack/xcode-project.tgz -R $R --clobber
[ "$2" = run ] && gh workflow run ios-testflight.yml -R $R --ref ci/ios-signing -f tag="$T" || true
echo uploaded
