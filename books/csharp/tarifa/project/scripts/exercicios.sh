#!/usr/bin/env bash
set -euo pipefail
cd /work
export DOTNET_CLI_UI_LANGUAGE=en
temp=$(mktemp -d)
trap 'rm -r -- "$temp"' EXIT
python3 scripts/etapas.py "$temp"

fail() {
  local rc=0
  dotnet test --project tests/Checks --filter-class "$1" >"$temp/test" 2>&1 || rc=$?
  if [[ $rc != 2 ]] || ! grep -Fq "failed $1.$2" "$temp/test" || ! grep -Fq "$3" "$temp/test"; then
      tail -32 "$temp/test"
      exit 1
  fi
  echo "Confirmado $1.$2"
}
pass() {
  dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests "$2" > "$temp/test" 2>&1 || { tail -32 "$temp/test";exit 1; }
  echo "Controle verde $1"
}

# Fronteiras de tempo, cálculo por degraus e um controle que mascara a divisão inteira.
s=src/Tarifa/Meter.cs
cd "$temp/02f"
sed -i 's/stay <= Grace/(int)stay.TotalMinutes <= (int)Grace.TotalMinutes/' "$s"
fail MeterTests PrimeiroInstantePago 'Expected: 600'
cd "$temp/03f"
sed -i 's/paid <= FirstBand/paid < FirstBand/' "$s"
fail MeterTests CobraAFaixaIniciada 'Actual:   850'
cd "$temp/04f"
sed -i 's/excess.Ticks - 1/excess.Ticks/' "$s"
fail MeterTests SegundaFracaoExtra 'Actual:   1100'
cd "$temp/05b"
sed -i -e 's/Quote(TimeSpan.FromMinutes(41))/Quote(TimeSpan.FromMinutes(11))/' -e 's/Assert.Equal(850, price.Cents)/Assert.Equal(600, price.Cents)/' -e 's/8[.]50m/6m/' tests/Checks/MeterTests.cs
pass MeterTests 14

# A extração mantém a falha na última data. Só a nova conta a resolve.
cd "$temp/07e"
sed -i '$d' tests/Checks/WindowTests.cs
cat >>tests/Checks/WindowTests.cs <<'EOF'

    [Fact]
    public void UltimaData()
    {
        var end = DateTimeOffset.MaxValue;
        Assert.Equal(600, Meter.Between(end.AddMinutes(-11), end).Cents);
    }
}
EOF
fail WindowTests UltimaData 'ArgumentOutOfRangeException'
cp "../07f/$s" "$s"
pass WindowTests 4
# A prova de limite continua separada do contrato de datas do pátio.
cp "../12p/$s" "$s"
pass WindowTests 4

# Mude o calendário e, em seguida, o instante em que o teste consulta o balcão.
cd "$temp/07f"
sed -i 's/TimeSpan.FromHours(-3)/TimeSpan.Zero/' "$s"
fail CalendarTests CortaNoHorarioDoPatio 'Expected: 1200'
pass MeterTests 18
for f in 08r 08g; do
  cd "$temp/$f"
  sed -i -e 's/Minutes(-15)/Minutes(-5)/' -e 's/Equal(600/Equal(0/' -e 's/Equal(1200/Equal(0/' tests/Checks/DeskTests.cs
  pass DeskTests 1
done
cd "$temp/09f"
sed -i 's/FakeTimeProvider(Noon)/FakeTimeProvider(Noon.AddDays(1))/' tests/Checks/ApiTests.cs
fail ApiTests SaidaDepoisDeQuarentaEUmMinutos 'Expected: 850'
grep -q 'failed ApiTests.RecusaEntradaInvalida' "$temp/test"

# Mantenha o relógio parado e varie a entrada, com e sem o preço constante.
cp ../09h/tests/Checks/ApiTests.cs tests/Checks/
sed -i 's/AddMinutes(-41)/AddMinutes(-40)/;s/Assert.Equal(850, body/Assert.Equal(600, body/' tests/Checks/ApiTests.cs
pass ApiTests 4
cp src/Booth/Program.cs "$temp/booth"
sed -i 's/new { amount.Cents }/new { Cents = 850 }/' src/Booth/Program.cs
fail ApiTests SaidaDepoisDeQuarentaEUmMinutos 'Expected: 600'
sed -i 's/new { Cents = 850 }/new { Cents = 600 }/' src/Booth/Program.cs
pass ApiTests 4
cp ../09h/tests/Checks/ApiTests.cs tests/Checks/
fail ApiTests SaidaDepoisDeQuarentaEUmMinutos 'Expected: 850'
cp "$temp/booth" src/Booth/Program.cs
pass ApiTests 4

# Siga o caminho A até o fim, conservando o primeiro teste HTTP em vermelho.
cd "$temp/10x"
cp ../10g/tests/Checks/VoucherTests.cs tests/Checks/
cp "../10g/$s" "$s"
pass VoucherTests 4
fail ApiTests AceitaCortesia 'Expected: 650'
cp ../10h/src/Booth/Program.cs src/Booth/
pass ApiTests 5

# Sonde o legado e confirme que a remoção de um espaço chega até o visor.
cd "$temp/11c"
cat >tests/Checks/PrinterTests.cs <<'EOF'
using Tarifa;
using Xunit;

public class PrinterTests
{
    [Fact]
    public void ObservaZero() => Assert.Equal("?", LegacyPrinter.Line(0));
}
EOF
fail PrinterTests ObservaZero 'L|ISENTO '
cd "$temp/11f"
sed -i 's/ISENTO /ISENTO/' src/Tarifa/LegacyPrinter.cs
fail PrinterTests PreservaLinha 'L|ISENTO '
fail ApiTests AceitaCortesia 'L|ISENTO '

# Uma alternativa comum no desafio deixa de fora a igualdade.
cd "$temp/12p"
cp "$s" "$temp/meter-12p"
sed -i 's/Cents >= DoubleVoucherAt/Cents > DoubleVoucherAt/' "$s"
fail VoucherTests AplicaUmaCortesia 'Expected: 1200'
cp "$temp/meter-12p" "$s"
# Truncar os minutos deixa passar uma entrada um tick no futuro.
sed -i 's/ThrowIfLessThan(elapsed, TimeSpan.Zero)/ThrowIfLessThan((int)elapsed.TotalMinutes, 0)/' "$s"
pass WindowTests 3
fail EdgeTests PreservaOTick 'Actual:   OK'
cp "$temp/meter-12p" "$s"
pass EdgeTests 17
# Uma diária por intervalo de 24 horas perderia uma data nas duas pontas.
sed -i 's/return new(segments.Sum(DayPrice));/return new(Math.Min(31 * DailyCap, segments.Sum(DayPrice)));/' "$s"
pass WindowTests 3
fail ApiTests AceitaCortesia 'Expected: 51200'

echo 'Exercícios verificados'
