#!/bin/sh
# Run from the project root. Optional offline tool. Windows builds embed the PNGs.
set -eu
mkdir -p build assets/ginger
g++ -std=c++17 -O3 -Wall -Wextra -fopenmp tools/fur/bake.cpp -lz -o build/bake
OMP_NUM_THREADS=${OMP_NUM_THREADS:-3} build/bake "$@"
