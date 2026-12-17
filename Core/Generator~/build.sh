#!/bin/bash
# Offline build using Unity 6000.7 or newer and private caches.
set -e
cd "$(dirname "$0")"
exec python -B build.py "$@"
