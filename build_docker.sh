#!/bin/bash
NAMESPACE="${1:-codebase_b1124_app}"
docker build -t "$NAMESPACE" .