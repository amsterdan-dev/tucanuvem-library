#!/usr/bin/env bash
# Uso: bash .github/precisa-publicar.sh BASE REVISÃO
set -euo pipefail
base=$1
head=$2
if [[ -z "$base" || "$base" == 0000000000000000000000000000000000000000 ]]; then
  echo true
  exit 0
fi

# Somente documentação do repositório. Markdown dentro de books/ é conteúdo.
if git diff --quiet --no-renames "$base" "$head" -- . \
  ':(exclude,top)docs/' \
  ':(exclude,top,glob).agents/skills/*/SKILL.md' \
  ':(exclude,top,glob,icase)*.md' ':(exclude,top,glob,icase)*.mdx' \
  ':(exclude,top,icase)README' ':(exclude,top,icase)README.txt' \
  ':(exclude,top,icase)README.rst' ':(exclude,top,icase)README.adoc' \
  ':(exclude,top,glob,icase).github/**/*.md' ':(exclude,top,glob,icase).github/**/*.mdx'; then
  echo false
else
  result=$?
  if [[ "$result" != 1 ]]; then exit "$result"; fi
  echo true
fi
