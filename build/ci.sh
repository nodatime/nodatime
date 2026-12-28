#!/bin/bash

# Usage: ci.sh [--include-slow-tests]

set -e

if [[ $# -gt 1 || ( $# -eq 1 && "$1" != "--include-slow-tests" ) ]]
then
  echo "Usage: ci.sh [--include-slow-tests]"
  exit 1
fi

declare -r ROOT=$(realpath $(dirname $0)/..)
cd $ROOT

export ContinuousIntegrationBuild=true
dotnet build -c Release src/NodaTime.slnx
dotnet test -c Release src/NodaTime.Test
dotnet test -c Release src/NodaTime.Demo

dotnet build -c Release src/NodaTime.TzdbCompiler
dotnet test -c Release src/NodaTime.TzdbCompiler.Test

# Publish the AOT compatibility app as an additional step to
# find any AOT-problematic code.
dotnet publish src/NodaTime.AotCompatibilityTestApp

# Pack the production projects, for compatibility testing.
dotnet pack src/NodaTime
dotnet pack src/NodaTime.Testing

# Test with coverage
dotnet test -c Release \
  --collect:"XPlat Code Coverage" --results-directory:coverage \
  --settings src/NodaTime.Test/coverlet.runsettings \
  src/NodaTime.Test

# Run slow tests if requested
if [[ "$1" == "--include-slow-tests" ]]
then
  dotnet test -c Release --filter TestCategory=Slow \
    --collect:"XPlat Code Coverage" --results-directory:coverage \
    --settings src/NodaTime.Test/coverlet.runsettings \
    src/NodaTime.Test
fi
