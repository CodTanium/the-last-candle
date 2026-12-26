#!/bin/bash
# Imports everything new from the Blender workshop: monsters (ForgeBuilder) or things (ObjectBuilder).  forge-import.sh monsters|things
C=ForgeBuilder; N=6; [ "$1" = things ] && C=ObjectBuilder && N=14
for i in $(seq 40); do r=$(unity command script eval "return TypeO.EditorTools.$C.Build($N);" --project-path "$(cygpath -w "$PWD")" --caller plugin --skill unity-pipeline --timeout 400 2>&1); echo "$r" | grep -E "human|HUMAN|floor|rror" | cut -c1-160; echo "$r" | grep -q MORE || break; done; echo "import done"
