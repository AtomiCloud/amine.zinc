{ pkgs, packages }:
with packages;
{
  system = [
  ];

  dev = [
    git
  ];

  infra = [
  ];

  main = [
    dotnet
  ];

  lint = [
    treefmt
    gitlint
    shellcheck
  ];

  releaser = [
  ];

}
