#!/usr/bin/env bash
# Animated Cupid splash for `make server` / `make client`.
# Plays for ~2s using ANSI escape codes (cursor moves + colors), then exits so
# the real dotnet command can take over the terminal.
#
# Usage: cupid.sh SERVER | cupid.sh CLIENT
set -u

role="${1:-APP}"

# Non-interactive (piped/CI) or NO_COLOR: skip the animation, print a plain banner.
if [ ! -t 1 ] || [ -n "${NO_COLOR:-}" ]; then
  printf '\n  >>=====> CHAOTIC CUPID :: %s\n\n' "$role"
  exit 0
fi

esc=$'\033'
PINK="${esc}[95m"; RED="${esc}[91m"; YEL="${esc}[93m"; CYN="${esc}[96m"; GRN="${esc}[92m"
DIM="${esc}[2m"; B="${esc}[1m"; R="${esc}[0m"
HIDE="${esc}[?25l"; SHOW="${esc}[?25h"; HOME="${esc}[H"; CLRJ="${esc}[J"

badge="$CYN"
[ "$role" = "SERVER" ] && badge="$GRN"

cleanup() { printf '%s%s' "$SHOW" "$R"; }
trap cleanup EXIT INT TERM

# Heart sits at a fixed column; the arrow travels toward it. We pad on the PLAIN
# string (no escape codes) so the column math stays correct, then colorize.
action() { # $1 = leading spaces before the arrow, $2 = heart glyph
  local lead body
  lead=$(printf '%*s' "$1" '')
  body=$(printf '%-30s' "}${lead}>>--->")
  printf '%s%s%s%s%s' "$CYN" "$body" "$R" "${RED}${B}" "$2"
}

draw() { # $1 = action line, $2 = subtitle
  printf '%s%s%s' "$HOME" "
   ${PINK}${B}love is chaos${R}   ${RED}❤${R}

        ${YEL}.-\"\"\"-.${R}
       ${YEL}/${R} ${B}o   o${R} ${YEL}\\${R}
       ${YEL}\\${R}  ${RED}\\_/${R}  ${YEL}/${R}     ${PINK}${B}C H A O T I C   C U P I D${R}
        ${YEL}\`-----'${R}
     $1

   ${badge}${B}»» ${role} ««${R}   ${DIM}$2${R}
" "$CLRJ"
}

printf '%s%s' "${esc}[2J" "$HIDE"   # clear once, hide cursor

draw "$(action 1 '♡')" "warming up the bow..."        ; sleep 0.30
for pad in 0 4 8 12 16 20 24; do
  draw "$(action "$pad" '♡')" "loosing the arrow..."  ; sleep 0.16
done
draw "$(action 24 '♥')" "direct hit!"                 ; sleep 0.25
draw "                      ${YEL}✦${R} ${RED}${B}♥${R} ${YEL}✦${R}   ${PINK}it's a match!${R}" "love is in the air" ; sleep 0.45
printf '\n'
