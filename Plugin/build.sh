#!/bin/bash
# compile the plugin (and the test plugin with: ./build.sh test). No .NET SDK on this PC: Unity's own compiler
cd "$(dirname "$0")"; U="C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data"; S="C:/Program Files (x86)/Steam/steamapps/common/U3DS"; M="$S/Unturned_Data/Managed"; K="$S/Modules/Rocket.Unturned"; mkdir -p Bin
r=(); for d in mscorlib netstandard System System.Core System.Xml Assembly-CSharp UnityEngine UnityEngine.CoreModule UnityEngine.PhysicsModule UnityEngine.AnimationModule com.rlabrecque.steamworks.net SDG.NetTransport SDG.NetPak.Runtime SystemEx UnityEx UnturnedDat UnturnedEx; do [ -f "$M/$d.dll" ] && r+=("-r:$M/$d.dll"); done; for d in API Core Unturned; do r+=("-r:$K/Rocket.$d.dll"); done
c() { "$U/NetCoreRuntime/dotnet.exe" "$U/DotNetSdkRoslyn/csc.dll" -nologo -noconfig -nostdlib+ -langversion:10 -target:library -optimize+ -deterministic+ -nowarn:0618,1701,1702 "${r[@]}" "$@"; }
c -out:Bin/WarTripod.dll Source/*.cs || exit 1; echo "plugin ok $(stat -c %s Bin/WarTripod.dll) bytes"
[ "$1" = test ] && { c -r:Bin/WarTripod.dll -out:Bin/TripodCheck.dll Test/*.cs || exit 1; echo "test plugin ok"; }; true
