#!/bin/bash

# Cardmarket Price Updater is now PlutoPrice Updater. This script is kept so the old
# install command keeps working - it downloads and runs scripts/updatePlutoPriceUpdater.sh.
curl -fsSL "https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/main/scripts/updatePlutoPriceUpdater.sh" | bash -s -- "$@"
